using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ES.Common.Helpers
{
    /// <summary>
    /// Updates the data of the previous versions (%localappdata%\EsMarket and %temp%\EsMarket) to the folders of <see cref="PathHelper"/>.
    /// The files are copied and compared, then the previous ones are moved to Temp\{previous program version} with their own names,
    /// so that they can be put back by hand to use the previous version again.
    /// </summary>
    public static class PreviousDataManager
    {
        private static readonly string[] CacheNames = { "ActiveProductsData", "AnalysisProductData", "EstimatesProductData" };

        private enum FileKind
        {
            Servers,
            General,
            Settings,
            Data,
            Draft,
            Cache
        }
        private class PreviousFile
        {
            public string Path;
            public FileKind Kind;
            public long MemberId;
            /// <summary>Data and cache files: the name without the member id</summary>
            public string Name;
        }

        private static string PreviousLocalPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.EsMarketAppName); }
        }
        private static string PreviousTempPath
        {
            get { return Path.Combine(Path.GetTempPath(), Constants.EsMarketAppName); }
        }

        #region Update
        public static bool HasData()
        {
            return GetFiles().Any();
        }

        /// <param name="previousVersion">Program version the files belong to</param>
        /// <param name="getServerTypes">Which registered servers there are: personal, central. Called after the server list is updated.</param>
        /// <param name="onServersCopied">Changes the copied server list to the current format</param>
        /// <param name="onUpdated">Marks the data as updated, runs when everything else is done</param>
        public static List<LoadingStep> GetUpdateSteps(string previousVersion, Func<Tuple<bool, bool>> getServerTypes, Action onServersCopied, Action onUpdated)
        {
            var files = GetFiles();
            var steps = new List<LoadingStep>();

            foreach (var file in files.Where(s => s.Kind == FileKind.Servers))
            {
                steps.Add(new LoadingStep("Սերվերների ցանկ", () =>
                {
                    Copy(file.Path, PathHelper.GetDataServerSettingsFilePath());
                    onServersCopied();
                }, true));
            }
            foreach (var file in files.Where(s => s.Kind == FileKind.General))
            {
                steps.Add(new LoadingStep("Ընդհանուր կարգավորումներ", () => Copy(file.Path, PathHelper.GetGeneralSettingsFilePath()), true));
            }
            foreach (var group in files.Where(s => s.Kind != FileKind.Servers && s.Kind != FileKind.General).GroupBy(s => s.MemberId).OrderBy(s => s.Key))
            {
                var items = group.ToList();
                steps.Add(new LoadingStep(string.Format("Համակարգ {0}", group.Key), () => CopyMemberFiles(items, getServerTypes()), true));
            }
            steps.Add(new LoadingStep("Հին ֆայլերի պահպանում", () => MoveToTemp(files, previousVersion, getServerTypes()), true));
            steps.Add(new LoadingStep("Ավարտ", onUpdated, true));
            return steps;
        }

        private static List<PreviousFile> GetFiles()
        {
            var files = new List<PreviousFile>();
            AddFile(files, Path.Combine(PreviousLocalPath, "Dss.conf"), FileKind.Servers);
            AddFile(files, Path.Combine(PreviousLocalPath, "Gsd.conf"), FileKind.General);
            AddMemberFiles(files, PreviousLocalPath, "Msd", "conf", FileKind.Settings);
            AddMemberFiles(files, PreviousTempPath, "Compensations", "xml", FileKind.Data);
            foreach (var name in CacheNames) AddMemberFiles(files, PreviousTempPath, name, "xml", FileKind.Cache);

            var draftsPath = Path.Combine(PreviousTempPath, "AutoSave");
            if (Directory.Exists(draftsPath))
            {
                foreach (var folder in Directory.GetDirectories(draftsPath))
                {
                    long memberId;
                    if (!long.TryParse(Path.GetFileName(folder), out memberId)) continue;
                    files.AddRange(Directory.GetFiles(folder).Select(s => new PreviousFile { Path = s, Kind = FileKind.Draft, MemberId = memberId }));
                }
            }
            return files;
        }
        private static void AddFile(List<PreviousFile> files, string path, FileKind kind)
        {
            if (File.Exists(path)) files.Add(new PreviousFile { Path = path, Kind = kind });
        }
        private static void AddMemberFiles(List<PreviousFile> files, string folder, string name, string extension, FileKind kind)
        {
            if (!Directory.Exists(folder)) return;
            var regex = new Regex(string.Format(@"^{0}_(\d+)\.{1}$", name, extension), RegexOptions.IgnoreCase);
            foreach (var path in Directory.GetFiles(folder))
            {
                var match = regex.Match(Path.GetFileName(path));
                long memberId;
                if (match.Success && long.TryParse(match.Groups[1].Value, out memberId)) files.Add(new PreviousFile { Path = path, Kind = kind, MemberId = memberId, Name = name });
            }
        }

        /// <summary>
        /// The previous versions kept the files of the personal and the central member with the same id together.
        /// They are given to the servers that are registered; without servers it is not known, so to both.
        /// </summary>
        private static List<bool> GetSections(Tuple<bool, bool> serverTypes)
        {
            var hasPersonal = serverTypes.Item1;
            var hasCentral = serverTypes.Item2;
            var sections = new List<bool>();
            if (hasPersonal || !hasCentral) sections.Add(false);
            if (hasCentral || !hasPersonal) sections.Add(true);
            return sections;
        }

        private static void CopyMemberFiles(List<PreviousFile> files, Tuple<bool, bool> serverTypes)
        {
            var sections = GetSections(serverTypes);
            foreach (var file in files)
            {
                switch (file.Kind)
                {
                    case FileKind.Draft:
                        // Only to one: the same invoice must not be restored in both the personal and the central server
                        var folder = PathHelper.GetMemberDraftsPath(file.MemberId, sections.First());
                        Copy(file.Path, folder != null ? Path.Combine(folder, Path.GetFileName(file.Path)) : null);
                        break;
                    case FileKind.Settings:
                        foreach (var isCentral in sections) Copy(file.Path, PathHelper.GetMemberSettingsFilePath(file.MemberId, isCentral));
                        break;
                    case FileKind.Data:
                        foreach (var isCentral in sections) Copy(file.Path, PathHelper.GetMemberDataFilePath(file.MemberId, file.Name, isCentral));
                        break;
                    case FileKind.Cache:
                        try
                        {
                            foreach (var isCentral in sections) Copy(file.Path, PathHelper.GetMemberCacheFilePath(file.MemberId, file.Name, isCentral));
                        }
                        catch (Exception)
                        {
                            //Ignore, it is created again
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// A file that is already there is from an update that was not finished, and the previous version can have been used after it, so it is replaced
        /// </summary>
        private static void Copy(string previousPath, string path)
        {
            if (string.IsNullOrEmpty(path)) throw new IOException("The folder can not be created.");
            // Already updated by another copy of the program
            if (!File.Exists(previousPath) && File.Exists(path)) return;
            // Copied aside and then renamed: an interrupted copy never looks like a ready file
            var copy = string.Format("{0}.{1}.tmp", path, Guid.NewGuid().ToString("N"));
            try
            {
                File.Copy(previousPath, copy);
                if (!File.ReadAllBytes(previousPath).SequenceEqual(File.ReadAllBytes(copy))) throw new IOException("The copy is different from the file.");
                if (File.Exists(path)) File.Replace(copy, path, null);
                else File.Move(copy, path);
            }
            finally
            {
                if (File.Exists(copy)) File.Delete(copy);
            }
        }
        #endregion Update

        #region Temp
        private static void MoveToTemp(List<PreviousFile> files, string previousVersion, Tuple<bool, bool> serverTypes)
        {
            var section = GetSections(serverTypes).First();
            // The file can have been moved already, before the update was interrupted or repeated
            var items = files.Where(s => File.Exists(s.Path)).Select(s => Tuple.Create(s, GetTempFilePath(s, section))).ToList();
            if (!items.Any()) return;

            var root = GetTempFolder(previousVersion, items.Select(s => s.Item2).ToList());
            Directory.CreateDirectory(root);

            // Before the move: whatever happens then, it is known where the files are from
            var text = new StringBuilder();
            if (!File.Exists(Path.Combine(root, TempDataManager.RestoreFileName)))
            {
                text.AppendLine(string.Format("ES Market {0} և ավելի հին տարբերակների ֆայլերը։", previousVersion));
                text.AppendLine();
                text.AppendLine("Այս պանակը ծրագիրն ինքը կհեռացնի տվյալների հաջորդ թարմացումից հետո։");
                text.AppendLine();
                text.AppendLine("Հին տարբերակին վերադառնալու համար.");
                text.AppendLine("1. Փակեք ծրագրի բոլոր օրինակները։");
                text.AppendLine("2. Այս ֆայլերը պատճենեք ներքևում նշված տեղերը։");
                text.AppendLine(string.Format("3. Ջնջեք այս ֆայլը՝ {0}", PathHelper.GetDataVersionFilePath()));
                text.AppendLine("   Այդ դեպքում նոր տարբերակը հետագայում նորից կառաջարկի թարմացնել տվյալները։");
                text.AppendLine();
            }
            text.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            foreach (var item in items) text.AppendLine(string.Format("{0}  ->  {1}", item.Item2, item.Item1.Path));
            File.AppendAllText(Path.Combine(root, TempDataManager.RestoreFileName), text.ToString(), Encoding.UTF8);

            // All or nothing: if the user gives up, the previous version must find all its files
            var moved = new List<Tuple<string, string>>();
            foreach (var item in items)
            {
                var path = Path.Combine(root, item.Item2);
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.Move(item.Item1.Path, path);
                    moved.Add(Tuple.Create(item.Item1.Path, path));
                }
                catch (Exception)
                {
                    // It can be created again, so it does not stop the update
                    if (item.Item1.Kind == FileKind.Cache) continue;
                    foreach (var file in moved) MoveBack(file.Item2, file.Item1, root);
                    DeleteEmptyArchive(root);
                    throw;
                }
            }
        }

        /// <summary>One file that can not be put back must not leave the others in Temp. Its place is written in the text file.</summary>
        private static void MoveBack(string path, string previousPath, string root)
        {
            try
            {
                File.Move(path, previousPath);
            }
            catch (Exception)
            {
                try
                {
                    // This archive is not deleted later
                    File.AppendAllText(Path.Combine(root, TempDataManager.NotRestoredFileName), string.Format("{0}  ->  {1}{2}", path, previousPath, Environment.NewLine), Encoding.UTF8);
                }
                catch (Exception)
                {
                    //Ignore, the others still have to be put back
                }
            }
        }

        /// <summary>After a failed update there is nothing to keep, and the archive must not take the place of the real last one</summary>
        private static void DeleteEmptyArchive(string root)
        {
            try
            {
                if (Directory.GetFiles(root, "*", SearchOption.AllDirectories).All(s => Path.GetFileName(s) == TempDataManager.RestoreFileName)) Directory.Delete(root, true);
            }
            catch (Exception)
            {
                //Ignore
            }
        }

        /// <summary>The same folders as in the main place, the previous file names</summary>
        private static string GetTempFilePath(PreviousFile file, bool isCentral)
        {
            var name = Path.GetFileName(file.Path);
            switch (file.Kind)
            {
                case FileKind.Servers:
                case FileKind.General:
                    return Path.Combine(PathHelper.ConfigFolderName, name);
                case FileKind.Settings:
                    return Path.Combine(PathHelper.GetMemberFolder(file.MemberId, isCentral), PathHelper.ConfigFolderName, name);
                case FileKind.Data:
                    return Path.Combine(PathHelper.GetMemberFolder(file.MemberId, isCentral), PathHelper.DataFolderName, name);
                case FileKind.Draft:
                    return Path.Combine(PathHelper.GetMemberFolder(file.MemberId, isCentral), PathHelper.DraftsFolderName, name);
                default:
                    return Path.Combine(PathHelper.GetMemberFolder(file.MemberId, isCentral), PathHelper.CacheFolderName, name);
            }
        }

        /// <summary>Temp\{version}, or Temp\{version} (2) if the first one already has these files from a previous update</summary>
        private static string GetTempFolder(string version, List<string> files)
        {
            for (var i = 1; ; i++)
            {
                var folder = Path.Combine(PathHelper.TempPath, i == 1 ? version : string.Format("{0} ({1})", version, i));
                if (!files.Any(s => File.Exists(Path.Combine(folder, s)))) return folder;
            }
        }

        #endregion Temp
    }
}
