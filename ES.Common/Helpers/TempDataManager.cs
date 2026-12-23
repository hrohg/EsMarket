using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ES.Common.Helpers
{
    /// <summary>
    /// Looks after the temporary files of the program: every kind of them has its own rule in <see cref="CleanUp"/>.
    /// It is run when the program can work with the data, i.e. after a successful update. Nothing is asked.
    /// Files that are not recognized are never touched.
    /// </summary>
    public static class TempDataManager
    {
        /// <summary>It is in every archive: tells where the files are from. The time of the file is the time of the archive.</summary>
        internal const string RestoreFileName = "Վերականգնում.txt";
        /// <summary>The update failed and these files could not be put back, so the archive has the only copy of them</summary>
        internal const string NotRestoredFileName = "Չվերադարձված ֆայլեր.txt";

        private const string DeletedExtension = ".deleted";
        private static readonly TimeSpan CopyAge = TimeSpan.FromDays(1);
        private static readonly Regex CopyRegex = new Regex(@"\.[0-9a-f]{32}\.tmp$", RegexOptions.IgnoreCase);

        #region External methods
        public static void CleanUp()
        {
            Run(DeletePreviousArchives);
            Run(DeleteUnfinishedCopies);
        }
        #endregion External methods

        #region Internal methods
        /// <summary>
        /// Archives of the previous versions: the last one is kept until the next update, then the new one takes its place.
        /// </summary>
        private static void DeletePreviousArchives()
        {
            if (!Directory.Exists(PathHelper.TempPath)) return;

            // The deleting was interrupted
            foreach (var folder in Directory.GetDirectories(PathHelper.TempPath, "*" + DeletedExtension)) Run(() => Directory.Delete(folder, true));

            var archives = Directory.GetDirectories(PathHelper.TempPath)
                .Where(s => !s.EndsWith(DeletedExtension, StringComparison.OrdinalIgnoreCase))
                .Where(s => File.Exists(Path.Combine(s, RestoreFileName)) && !File.Exists(Path.Combine(s, NotRestoredFileName)))
                .OrderByDescending(s => File.GetLastWriteTimeUtc(Path.Combine(s, RestoreFileName))).ToList();
            foreach (var archive in archives.Skip(1))
            {
                Run(() =>
                {
                    // Renamed first: a folder that is in use stays whole, and a half deleted one never looks like an archive
                    var deleted = string.Format("{0}.{1}{2}", archive, Guid.NewGuid().ToString("N"), DeletedExtension);
                    Directory.Move(archive, deleted);
                    Directory.Delete(deleted, true);
                });
            }
        }

        /// <summary>
        /// Files are written aside and then renamed. A copy that is left is from a program that was interrupted; a new one can be in use.
        /// </summary>
        private static void DeleteUnfinishedCopies()
        {
            if (!Directory.Exists(PathHelper.RootPath)) return;
            foreach (var file in GetFiles(PathHelper.RootPath).Where(s => CopyRegex.IsMatch(s) && DateTime.UtcNow - File.GetLastWriteTimeUtc(s) > CopyAge))
            {
                Run(() => File.Delete(file));
            }
        }

        /// <summary>Files of the program, without the archives</summary>
        private static List<string> GetFiles(string folder)
        {
            var files = Directory.GetFiles(folder).ToList();
            foreach (var item in Directory.GetDirectories(folder).Where(s => !string.Equals(s, PathHelper.TempPath, StringComparison.OrdinalIgnoreCase))) files.AddRange(GetFiles(item));
            return files;
        }

        /// <summary>A file that is in use is left for the next time and must not stop the others</summary>
        private static void Run(Action action)
        {
            try
            {
                action();
            }
            catch (IOException)
            {
                //Ignore
            }
            catch (UnauthorizedAccessException)
            {
                //Ignore
            }
        }
        #endregion Internal methods
    }
}
