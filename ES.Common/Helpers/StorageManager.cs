using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace ES.Common.Helpers
{
    /// <summary>
    /// Looks after the local files of the program: <see cref="PathHelper"/> knows where they are, this class knows how long they live.
    ///   Config, Data     never deleted
    ///   Drafts           never deleted here: only the user decides to save or to delete them
    ///   Backup           files of the previous version, the last one is kept until the next update
    ///   Temp             everything in it, 30 days without a change: files that are being written, daily logs
    ///   Cache            90 days without a change, it is created again
    ///   *.damaged        copies of the files that could not be read, 90 days
    /// A new kind of temporary files needs only a folder in Temp. To keep it longer or shorter add the folder to <see cref="TempAges"/>.
    /// Outside of Temp and Cache only the files that are recognized are deleted.
    /// </summary>
    public static class StorageManager
    {
        /// <summary>It is in every backup: tells where the files are from. The time of the file is the time of the backup.</summary>
        internal const string RestoreFileName = "Վերականգնում.txt";
        /// <summary>The update failed and these files could not be put back, so the backup has the only copy of them</summary>
        internal const string NotRestoredFileName = "Չվերադարձված ֆայլեր.txt";
        internal const string DamagedExtension = ".damaged";

        private const string DeletedExtension = ".deleted";
        private static readonly TimeSpan TempAge = TimeSpan.FromDays(30);
        /// <summary>Folders of Temp with an age of their own; for the others it is <see cref="TempAge"/></summary>
        private static readonly Dictionary<string, TimeSpan> TempAges = new Dictionary<string, TimeSpan>(StringComparer.OrdinalIgnoreCase);
        private static readonly TimeSpan CacheAge = TimeSpan.FromDays(90);
        private static readonly TimeSpan DamagedAge = TimeSpan.FromDays(90);
        private static readonly Regex EcrLogRegex = new Regex(@"^ecr_\d{8}\.log$", RegexOptions.IgnoreCase);

        #region Clean up
        /// <summary>
        /// Run it when the program can work with the data, i.e. after a successful update. Nothing is asked, everything deleted is written in the log.
        /// </summary>
        public static void CleanUp()
        {
            Run(DeletePreviousBackups);
            Run(CleanUpTemp);
            Run(() => DeleteOldFiles(PathHelper.GetMemberFolders().SelectMany(s => GetFiles(Path.Combine(s, PathHelper.CacheFolderName))), CacheAge));
            Run(() => DeleteOldFiles(GetFiles(Path.Combine(PathHelper.RootPath, PathHelper.ConfigFolderName)).Where(s => s.EndsWith(DamagedExtension, StringComparison.OrdinalIgnoreCase)), DamagedAge));
            // The logs were written there before
            Run(() => DeleteOldFiles(GetFiles(PathHelper.PreviousEcrLogPath).Where(s => EcrLogRegex.IsMatch(Path.GetFileName(s))), TempAge));
        }

        private static void CleanUpTemp()
        {
            DeleteOldFiles(GetFiles(PathHelper.TempPath), TempAge);
            if (!Directory.Exists(PathHelper.TempPath)) return;
            foreach (var folder in Directory.GetDirectories(PathHelper.TempPath))
            {
                TimeSpan age;
                if (!TempAges.TryGetValue(Path.GetFileName(folder), out age)) age = TempAge;
                Run(() => DeleteOldFiles(Directory.GetFiles(folder, "*", SearchOption.AllDirectories), age));
            }
        }

        private static void DeletePreviousBackups()
        {
            if (!Directory.Exists(PathHelper.BackupPath)) return;

            // The deleting was interrupted
            foreach (var folder in Directory.GetDirectories(PathHelper.BackupPath, "*" + DeletedExtension)) Run(() => Directory.Delete(folder, true));

            var backups = Directory.GetDirectories(PathHelper.BackupPath)
                .Where(s => !s.EndsWith(DeletedExtension, StringComparison.OrdinalIgnoreCase))
                .Where(s => File.Exists(Path.Combine(s, RestoreFileName)) && !File.Exists(Path.Combine(s, NotRestoredFileName)))
                .OrderByDescending(s => File.GetLastWriteTimeUtc(Path.Combine(s, RestoreFileName))).ToList();
            foreach (var backup in backups.Skip(1))
            {
                Run(() =>
                {
                    // Renamed first: a folder that is in use stays whole, and a half deleted one never looks like a backup
                    var deleted = string.Format("{0}.{1}{2}", backup, Guid.NewGuid().ToString("N"), DeletedExtension);
                    Directory.Move(backup, deleted);
                    WriteLog(backup);
                    Directory.Delete(deleted, true);
                });
            }
        }

        private static void DeleteOldFiles(IEnumerable<string> files, TimeSpan age)
        {
            foreach (var file in files.Where(s => DateTime.UtcNow - File.GetLastWriteTimeUtc(s) > age).ToList())
            {
                Run(() =>
                {
                    File.Delete(file);
                    WriteLog(file);
                });
            }
        }

        private static string[] GetFiles(string folder)
        {
            return Directory.Exists(folder) ? Directory.GetFiles(folder) : new string[0];
        }

        private static void WriteLog(string deletedPath)
        {
            var path = PathHelper.GetStorageLogFilePath();
            if (path == null) return;
            Run(() => File.AppendAllText(path, string.Format("{0:yyyy-MM-dd HH:mm:ss}  Հեռացված է  {1}{2}", DateTime.Now, deletedPath, Environment.NewLine), Encoding.UTF8));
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
        #endregion Clean up

        #region Write
        /// <summary>
        /// Writes the file in Temp and then puts it in its place: the file is always whole, the previous or the new one.
        /// </summary>
        /// <param name="path">The file to create or to replace</param>
        /// <param name="write">Creates the file with the given path</param>
        public static void Write(string path, Action<string> write)
        {
            Directory.CreateDirectory(PathHelper.TempPath);
            var temp = Path.Combine(PathHelper.TempPath, string.Format("{0}.{1}.tmp", Path.GetFileName(path), Guid.NewGuid().ToString("N")));
            try
            {
                write(temp);
                Replace(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private static void Replace(string source, string path)
        {
            const int attempts = 3;
            for (var i = 1; ; i++)
            {
                try
                {
                    if (File.Exists(path)) File.Replace(source, path, null);
                    else File.Move(source, path);
                    return;
                }
                catch (IOException)
                {
                    // Another program, for example an antivirus, can be reading it for a moment
                    if (i == attempts) throw;
                    Thread.Sleep(50);
                }
            }
        }

        /// <summary>The file can not be read and will be replaced by a new one, so a copy of it is kept for a while</summary>
        public static void KeepDamagedFile(string path)
        {
            Run(() =>
            {
                var copy = path + DamagedExtension;
                if (File.Exists(copy)) return;
                File.Copy(path, copy);
                File.SetLastWriteTimeUtc(copy, DateTime.UtcNow);
            });
        }
        #endregion Write
    }
}
