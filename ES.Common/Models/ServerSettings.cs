using System;
using System.Xml.Serialization;

namespace ES.Common.Models
{
    [Serializable]
    public class ServerSettings
    {
        private bool enableBackupSchedule;
        private int backupScheduleInterval;

        [XmlIgnore]
        public string Description { get; set; }
        [XmlIgnore]
        public bool IsValid { get; set; }
        [XmlIgnore]
        public bool IsLocal { get; set; }
        public string BackupDir { get; set; } = string.Empty;
        public bool EnableBackupSchedule { get => enableBackupSchedule; set => enableBackupSchedule = value; }
        public int BackupScheduleInterval { get => backupScheduleInterval; set => backupScheduleInterval = value; }
        public ServerSettings()
        {

        }
        public void InitializeProperties(string description, bool isValid, bool isLocal)
        {
            Description = description;
            IsValid = isValid;
            IsLocal = isLocal;
        }
    }
}
