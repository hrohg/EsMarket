using ES.Common.Helpers;
using System.Timers;
using System;
using ES.Business.Managers;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Media;
using ES.Common.Managers;

namespace ES.Business.Helpers
{
    public class DatabaseBackupScheduler
    {
        public delegate void OnDataUpdated();

        private static readonly Lazy<DatabaseBackupScheduler> _lazy = new Lazy<DatabaseBackupScheduler>(() => new DatabaseBackupScheduler());

        private Timer _timer;
        private bool _enableBackupSchedule;
        private int _backupScheduleInterval;

        public static DatabaseBackupScheduler Instance { get { return _lazy.Value; } }

        private DatabaseBackupScheduler()
        {

        }

        /// <summary>
        /// Enables or disables the periodic refresh functionality and sets the refresh interval.
        /// Restarts the timer only if there is a change in state or interval.
        /// </summary>
        /// <param name="enablePeriodicRefresh">True to enable periodic refresh; false to disable it.</param>
        /// <param name="periodicRefreshInterval">Refresh interval in minutes.</param>
        public void StartScheduler(bool enableBackupSchedule, int backupScheduleInterval)
        {
            if (_enableBackupSchedule == enableBackupSchedule && _backupScheduleInterval == backupScheduleInterval)
            {
                return;
            }

            _enableBackupSchedule = enableBackupSchedule;
            _backupScheduleInterval = backupScheduleInterval;

            TriggerTimer();
        }

        private void TriggerTimer()
        {
            if (_enableBackupSchedule)
            {
                string dbName = ApplicationManager.Instance.GetDbName();
                string backupDir = ApplicationManager.Instance.GetBackupDir();
                var files = Directory.GetFiles(backupDir).Where(f => f.StartsWith(dbName) && f.EndsWith(".bdb"));
                DateTime lastDate = DateTime.Now.AddHours(-_backupScheduleInterval);
                foreach (var file in files)
                {
                    string filePath = Path.Combine(backupDir, file);
                    if (File.Exists(filePath))
                    {
                        // Get the last modified date of the file
                        DateTime lastModified = File.GetLastWriteTime(filePath);
                        if (lastModified > lastDate) { lastDate = lastModified; }
                    }
                }
                int backupScheduleInterval = (DateTime.Now - lastDate).Hours;
                StartTimer(_backupScheduleInterval - backupScheduleInterval);
            }
            else
            {
                StopTimer();
            }
        }

        private void StartTimer(int backupScheduleInterval)
        {
            if (_timer == null)
            {
                _timer = new Timer();
                _timer.Elapsed += OnTimedEvent;
            }

            StopTimer();
            if (backupScheduleInterval > 0)
            {
                _timer.Interval = backupScheduleInterval * 60 * 60 * 1000; // Convert refresh interval from hours to milliseconds.
                _timer.AutoReset = false;
                _timer.Start();
            }
            else
            {
                BackupDb();
                StartTimer(_backupScheduleInterval);
            }
        }

        private void StopTimer()
        {
            if (_timer != null)
            {
                _timer.Stop();
            }
        }

        private void OnTimedEvent(object sender, ElapsedEventArgs e)
        {
            BackupDb();
            TriggerTimer();
        }

        private void BackupDb()
        {
            string backupDir = ApplicationManager.Instance.GetBackupDir();
            string dbName = ApplicationManager.Instance.GetDbName();
            if (string.IsNullOrEmpty(backupDir) || !ApplicationManager.Instance.IsServerLocal) return;
            int index = (DateTime.Now.Day % 3 + 24 % _backupScheduleInterval) % 3 + 1;
            string backupFilePath = Path.Combine(backupDir, $"{dbName}_{ApplicationManager.MemberId}_{index}.bdb");
            DatabaseManager.CreateDatabaseBackupInBackground(backupFilePath, (msg) => { MessageManager.OnMessage(msg); });            
        }
    }
}
