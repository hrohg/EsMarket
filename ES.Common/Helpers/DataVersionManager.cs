using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;

namespace ES.Common.Helpers
{
    public enum DataCompatibility
    {
        /// <summary>The program can work with the data</summary>
        Compatible,
        /// <summary>The data is of a previous version and has to be updated</summary>
        UpdateRequired,
        /// <summary>The data is of a newer version, this program can not work with it</summary>
        NewerData
    }

    /// <summary>
    /// Version of the local data. It is not the program version: it changes only when the files change so that the other version can not use them.
    /// Kept in Config\Version.xml together with the program that used the data last.
    /// </summary>
    public class DataVersionManager
    {
        /// <summary>
        /// 0: %localappdata%\EsMarket and %temp%\EsMarket, no version file (up to 2.11.26.6)
        /// 1: folders of <see cref="PathHelper"/>
        /// </summary>
        public const int CurrentDataVersion = 1;

        /// <summary>The last program version with the data version 0. These versions did not write their number anywhere.</summary>
        private const string LastUnversionedProgram = "2.11.26.6";

        #region External properties
        public DataCompatibility Compatibility { get; private set; }
        /// <summary>Version of the program that used the data last</summary>
        public string ProgramVersion { get; private set; }
        /// <summary>The program that used the data last, null: unknown, not there any more or it is this program</summary>
        public string ProgramPath { get; private set; }
        #endregion External properties

        #region Constructors
        private DataVersionManager()
        {
        }
        #endregion Constructors

        #region External methods
        public static DataVersionManager Check()
        {
            var result = new DataVersionManager { ProgramVersion = LastUnversionedProgram };
            var root = Load();
            int version;
            if (root == null || !int.TryParse((string)root.Element("DataVersion"), out version))
            {
                result.Compatibility = PreviousDataManager.HasData() ? DataCompatibility.UpdateRequired : DataCompatibility.Compatible;
                return result;
            }
            result.Compatibility = version == CurrentDataVersion ? DataCompatibility.Compatible : version < CurrentDataVersion ? DataCompatibility.UpdateRequired : DataCompatibility.NewerData;
            var programVersion = (string)root.Element("ProgramVersion");
            if (!string.IsNullOrEmpty(programVersion)) result.ProgramVersion = programVersion;
            result.ProgramPath = GetOtherProgram((string)root.Element("ProgramPath"), programVersion);
            return result;
        }

        /// <summary>
        /// Writes that the data is of the current version and is used by this program
        /// </summary>
        public static void Save(Assembly program)
        {
            var path = PathHelper.GetDataVersionFilePath();
            if (string.IsNullOrEmpty(path)) throw new IOException("The Config folder can not be created.");

            var root = Load();
            var data = new XElement("Version",
                new XElement("DataVersion", CurrentDataVersion),
                new XElement("ProgramVersion", program.GetName().Version.ToString()),
                new XElement("ProgramPath", program.Location));
            if (root != null && XNode.DeepEquals(root, data)) return;

            // Written aside and then replaced: the file is never half written
            var copy = string.Format("{0}.{1}.tmp", path, Guid.NewGuid().ToString("N"));
            try
            {
                data.Save(copy);
                if (File.Exists(path)) File.Replace(copy, path, null);
                else File.Move(copy, path);
            }
            finally
            {
                if (File.Exists(copy)) File.Delete(copy);
            }
        }
        #endregion External methods

        #region Internal methods
        /// <returns>null: there is no version file or it is damaged</returns>
        private static XElement Load()
        {
            var path = PathHelper.GetDataVersionFilePath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    return XElement.Load(file);
                }
            }
            catch (XmlException)
            {
                return null;
            }
        }

        /// <summary>Another version can have been put in the same place, so the version of the file is compared too</summary>
        private static string GetOtherProgram(string path, string version)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                return AssemblyName.GetAssemblyName(path).Version.ToString() == version ? path : null;
            }
            catch (Exception)
            {
                return null;
            }
        }
        #endregion Internal methods
    }
}
