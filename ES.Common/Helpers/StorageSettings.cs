using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace ES.Common.Helpers
{
    /// <summary>
    /// How many days <see cref="StorageManager"/> keeps the files. Kept in Config\Storage.xml, without the file the values below are used:
    /// <code>
    /// &lt;Storage&gt;
    ///   &lt;TempDays&gt;30&lt;/TempDays&gt;
    ///   &lt;LogDays&gt;90&lt;/LogDays&gt;
    ///   &lt;Folder Name="Logs\ECR" Days="180" /&gt;
    /// &lt;/Storage&gt;
    /// </code>
    /// The values are read before every clean up, so a change does not need a new version of the program.
    /// </summary>
    public class StorageSettings
    {
        private const int MinDays = 1;
        private const int MaxDays = 36500;

        public int TempDays { get; set; }
        public int LogDays { get; set; }
        public int CacheDays { get; set; }
        /// <summary>Copies of the files that could not be read</summary>
        public int DamagedDays { get; set; }
        /// <summary>Folders of Temp and Logs with an age of their own, for example Logs\ECR</summary>
        public Dictionary<string, int> FolderDays { get; private set; }

        public StorageSettings()
        {
            TempDays = 30;
            LogDays = 90;
            CacheDays = 90;
            DamagedDays = 90;
            FolderDays = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        /// <returns>null: the file can not be read or has a wrong value, so it is not known what can be deleted</returns>
        public static StorageSettings Load()
        {
            var settings = new StorageSettings();
            var path = PathHelper.GetStorageSettingsFilePath();
            if (path == null) return null;
            if (!File.Exists(path)) return settings;
            try
            {
                var root = XDocument.Load(path).Root;
                settings.TempDays = GetDays(root.Element("TempDays"), settings.TempDays);
                settings.LogDays = GetDays(root.Element("LogDays"), settings.LogDays);
                settings.CacheDays = GetDays(root.Element("CacheDays"), settings.CacheDays);
                settings.DamagedDays = GetDays(root.Element("DamagedDays"), settings.DamagedDays);
                foreach (var folder in root.Elements("Folder"))
                {
                    settings.FolderDays[(string)folder.Attribute("Name") ?? string.Empty] = ParseDays((string)folder.Attribute("Days"));
                }
                return settings;
            }
            catch (XmlException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        public void Save()
        {
            var path = PathHelper.GetStorageSettingsFilePath();
            if (path == null) throw new IOException("The folder of the settings can not be created.");
            if (new[] { TempDays, LogDays, CacheDays, DamagedDays }.Concat(FolderDays.Values).Any(s => !IsValid(s))) throw new InvalidOperationException(string.Format("The number of days must be from {0} to {1}.", MinDays, MaxDays));
            var data = new XElement("Storage",
                new XElement("TempDays", TempDays),
                new XElement("LogDays", LogDays),
                new XElement("CacheDays", CacheDays),
                new XElement("DamagedDays", DamagedDays),
                FolderDays.Select(s => new XElement("Folder", new XAttribute("Name", s.Key), new XAttribute("Days", s.Value))));
            StorageManager.Write(path, data.Save);
        }

        private static int GetDays(XElement element, int defaultDays)
        {
            return element == null ? defaultDays : ParseDays(element.Value);
        }

        private static int ParseDays(string value)
        {
            int days;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out days) || !IsValid(days)) throw new FormatException();
            return days;
        }

        private static bool IsValid(int days)
        {
            return days >= MinDays && days <= MaxDays;
        }
    }
}
