using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ES.Common.Helpers
{
    /// <summary>
    /// Local files of the program, in %localappdata%\ESS\EsMarket:
    ///   Config\                    common for all: Servers.conf, General.conf, Version.xml, Storage.xml
    ///   Personal\{member id}\      member of a personal server
    ///   Central\{member id}\       member of the central server
    ///   Demo\                      demo version
    ///   Backup\{program version}\  files of the previous version
    ///   Temp\                      files that can be deleted at any time: the ones that are being written
    ///   Logs\                      daily logs, a folder for each kind: ECR, Storage (what was deleted by StorageManager)
    /// Personal, Central and Demo have the same folders:
    ///   Config\   settings
    ///   Data\     data that must not be lost
    ///   Drafts\   invoices that are not saved yet
    ///   Cache\    files that can be deleted, they are created again
    /// How long the files are kept: <see cref="StorageManager"/>.
    /// When the files change so that the other version can not use them, increase <see cref="DataVersionManager.CurrentDataVersion"/>.
    /// </summary>
    public class PathHelper
    {
        private const string PersonalFolderName = "Personal";
        private const string CentralFolderName = "Central";
        private const string DemoFolderName = "Demo";
        private const string BackupFolderName = "Backup";
        private const string TempFolderName = "Temp";
        private const string LogsFolderName = "Logs";

        internal const string ConfigFolderName = "Config";
        internal const string DataFolderName = "Data";
        internal const string DraftsFolderName = "Drafts";
        internal const string CacheFolderName = "Cache";

        /// <summary>The active server is the central one. Set together with the server.</summary>
        public static bool IsCentralServer { get; set; }

        #region Folders
        internal static string RootPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Constants.CompanyName, Constants.EsMarketAppName); }
        }
        internal static string BackupPath
        {
            get { return Path.Combine(RootPath, BackupFolderName); }
        }
        internal static string TempPath
        {
            get { return Path.Combine(RootPath, TempFolderName); }
        }
        internal static string LogsPath
        {
            get { return Path.Combine(RootPath, LogsFolderName); }
        }
        /// <summary>ECR log files when no other folder is set</summary>
        public static string EcrLogPath
        {
            get { return Path.Combine(LogsPath, "ECR"); }
        }
        /// <summary>The previous default folder of the ECR log files: %TEMP%\ESS\ECR</summary>
        internal static string PreviousEcrLogPath
        {
            get { return Path.Combine(Path.GetTempPath(), Constants.CompanyName, "ECR"); }
        }
        /// <summary>Folders of all members that have local files, the demo included</summary>
        internal static List<string> GetMemberFolders()
        {
            var folders = new[] { PersonalFolderName, CentralFolderName }.Select(s => Path.Combine(RootPath, s)).Where(Directory.Exists).SelectMany(Directory.GetDirectories).ToList();
            var demo = Path.Combine(RootPath, DemoFolderName);
            if (Directory.Exists(demo)) folders.Add(demo);
            return folders;
        }
        /// <summary>Folder of the member in the root folder</summary>
        internal static string GetMemberFolder(long memberId, bool isCentral)
        {
            return memberId == Constants.DemoMemberId
                ? DemoFolderName
                : Path.Combine(isCentral ? CentralFolderName : PersonalFolderName, memberId.ToString(CultureInfo.InvariantCulture));
        }
        /// <summary>The folder is created. null: it can not be created</summary>
        private static string CreateFolder(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
            }
            catch (Exception)
            {
                return null;
            }
            return folder;
        }
        private static string GetFilePath(string folder, string name, string extension)
        {
            return CreateFolder(folder) != null ? Path.Combine(folder, string.Format("{0}.{1}", name, extension)) : null;
        }
        private static string GetCommonFilePath(string name, string extension)
        {
            return GetFilePath(Path.Combine(RootPath, ConfigFolderName), name, extension);
        }
        private static string GetMemberFilePath(long memberId, bool? isCentral, string folder, string name, string extension)
        {
            return GetFilePath(Path.Combine(RootPath, GetMemberFolder(memberId, isCentral ?? IsCentralServer), folder), name, extension);
        }
        #endregion Folders

        #region Common files
        public static string GetDataServerSettingsFilePath()
        {
            return GetCommonFilePath("Servers", Constants.ConfigFileExtantion);
        }
        public static string GetGeneralSettingsFilePath()
        {
            return GetCommonFilePath("General", Constants.ConfigFileExtantion);
        }
        internal static string GetDataVersionFilePath()
        {
            return GetCommonFilePath("Version", Constants.XmlFileExtantion);
        }
        internal static string GetStorageSettingsFilePath()
        {
            return GetCommonFilePath("Storage", Constants.XmlFileExtantion);
        }
        internal static string GetStorageLogFilePath()
        {
            return GetFilePath(Path.Combine(LogsPath, "Storage"), string.Format("storage_{0:yyyyMMdd}", DateTime.Today), "log");
        }
        #endregion Common files

        #region Member files
        // isCentral, null: the active server

        public static string GetMemberSettingsFilePath(long memberId, bool? isCentral = null)
        {
            return GetMemberFilePath(memberId, isCentral, ConfigFolderName, "Settings", Constants.ConfigFileExtantion);
        }
        /// <summary>Xml file with data that must not be lost</summary>
        public static string GetMemberDataFilePath(long memberId, string name, bool? isCentral = null)
        {
            return GetMemberFilePath(memberId, isCentral, DataFolderName, name, Constants.XmlFileExtantion);
        }
        /// <summary>Xml file that can be deleted and created again</summary>
        public static string GetMemberCacheFilePath(long memberId, string name, bool? isCentral = null)
        {
            return GetMemberFilePath(memberId, isCentral, CacheFolderName, name, Constants.XmlFileExtantion);
        }
        /// <summary>Folder of the invoices that are not saved yet</summary>
        public static string GetMemberDraftsPath(long memberId, bool? isCentral = null)
        {
            return CreateFolder(Path.Combine(RootPath, GetMemberFolder(memberId, isCentral ?? IsCentralServer), DraftsFolderName));
        }
        public static string GetMemberDraftFilePath(Guid draftId, long memberId)
        {
            var path = GetMemberDraftsPath(memberId);
            return string.IsNullOrEmpty(path) ? null : string.Format(@"{0}\_${1}.{2}", path, draftId, Constants.XmlFileExtantion);
        }
        #endregion Member files

        public static string ApplicationExecutablePath
        {
            get
            {
                return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + @"\";
            }
        }

    }
}
