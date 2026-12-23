using AccountingTools.Enums;
using ES.Business.Helpers;
using ES.Common.Enumerations;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Common.Models;
using ES.Data.Models;
using ES.Data.Models.Products;
using ES.DataAccess.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Transactions;
using System.Windows;
using System.Windows.Threading;
using static ES.Business.Helpers.EsSettingsManager;
using static System.Data.Entity.Infrastructure.Design.Executor;

namespace ES.Business.Managers
{
    public enum SyncronizeServersMode
    {
        DownloadMemberData,
        DownloadUserData,
        DownloadBaseData,
        SyncronizeBaseData,
        None
    }
    public class DatabaseManager : BaseManager
    {
        #region Connection Strings
        private static string GetServerConnectionString()
        {
            string providerName = "System.Data.SqlClient";
            string serverName = "bamboo.arvixe.com"; // "93.187.163.33,14033";
            string databaseName = "EsStockDb";

            // Initialize the connection string builder for the
            // underlying provider.
            SqlConnectionStringBuilder sqlBuilder =
                new SqlConnectionStringBuilder();

            // Set the properties for the data source.
            sqlBuilder.DataSource = serverName;
            sqlBuilder.InitialCatalog = databaseName;
            sqlBuilder.IntegratedSecurity = false;
            sqlBuilder.PersistSecurityInfo = true;
            sqlBuilder.MultipleActiveResultSets = true;
            sqlBuilder.UserID = "esstockdb_user"; // "sa";
            sqlBuilder.Password = "esstockdb@)!$"; //"academypbx569280";

            // Build the SqlConnection connection string.
            string providerString = sqlBuilder.ToString();

            // Initialize the EntityConnectionStringBuilder.
            EntityConnectionStringBuilder entityBuilder =
                new EntityConnectionStringBuilder();

            //Set the provider name.
            entityBuilder.Provider = providerName;

            // Set the provider-specific connection string.
            entityBuilder.ProviderConnectionString = providerString;

            // Set the Metadata location.
            entityBuilder.Metadata = @"res://*/Models.EsStockDbModel.csdl|res://*/Models.EsStockDbModel.ssdl|res://*/Models.EsStockDbModel.msl";
            return entityBuilder.ConnectionString;
        }
        private static string LocalhostConnectionString
        {
            get
            {
                string providerName = "System.Data.SqlClient";
                string serverName = @"localhost";
                string databaseName = "EsStockDb";
                string user = "sa";
                string pass = "hhgpas";

                // Initialize the connection string builder for the
                // underlying provider.
                SqlConnectionStringBuilder sqlBuilder =
                    new SqlConnectionStringBuilder();

                // Set the properties for the data source.
                sqlBuilder.DataSource = serverName;
                sqlBuilder.InitialCatalog = databaseName;
                sqlBuilder.IntegratedSecurity = true;
                sqlBuilder.MultipleActiveResultSets = true;
                sqlBuilder.ApplicationName = "EntityFramework";
                //sqlBuilder.UserID = "sa";
                //sqlBuilder.Password = "eslsqlserver@)!$";

                // Build the SqlConnection connection string.
                string providerString = sqlBuilder.ToString();

                // Initialize the EntityConnectionStringBuilder.
                EntityConnectionStringBuilder entityBuilder =
                    new EntityConnectionStringBuilder();

                //Set the provider name.
                entityBuilder.Provider = providerName;

                // Set the provider-specific connection string.
                entityBuilder.ProviderConnectionString = providerString;

                // Set the Metadata location.
                entityBuilder.Metadata = @"res://*/Models.EsStockDbModel.csdl|res://*/Models.EsStockDbModel.ssdl|res://*/Models.EsStockDbModel.msl";


                //return @"provider=System.Data.SqlClient;provider connection string=&quot;data source=localhost\ESL;initial catalog=ESStockDB;Integrated Security=True; MultipleActiveResultSets=True;App=EntityFramework&quot;";
                return CreateConnectionString(serverName, databaseName);
                //return entityBuilder.ConnectionString;
            }
        }
        private static string DefaultConnectionString
        {
            get
            {
                string providerName = "System.Data.SqlClient";
                string serverName = "ESLServer";
                string databaseName = "EsStockDb";

                // Initialize the connection string builder for the
                // underlying provider.
                SqlConnectionStringBuilder sqlBuilder =
                    new SqlConnectionStringBuilder();

                // Set the properties for the data source.
                sqlBuilder.DataSource = serverName;
                sqlBuilder.InitialCatalog = databaseName;
                sqlBuilder.IntegratedSecurity = false;
                sqlBuilder.PersistSecurityInfo = true;
                sqlBuilder.MultipleActiveResultSets = true;
                sqlBuilder.UserID = "sa";
                sqlBuilder.Password = "eslsqlserver@)!$";

                // Build the SqlConnection connection string.
                string providerString = sqlBuilder.ToString();

                // Initialize the EntityConnectionStringBuilder.
                EntityConnectionStringBuilder entityBuilder =
                    new EntityConnectionStringBuilder();

                //Set the provider name.
                entityBuilder.Provider = providerName;

                // Set the provider-specific connection string.
                entityBuilder.ProviderConnectionString = providerString;

                // Set the Metadata location.
                entityBuilder.Metadata = @"res://*/Models.EsStockDbModel.csdl|res://*/Models.EsStockDbModel.ssdl|res://*/Models.EsStockDbModel.msl";
                return entityBuilder.ConnectionString;
            }
        }
        private static string CreateConnectionString(string host, string catalog)
        {
            SqlConnectionStringBuilder sqlBuilder = new SqlConnectionStringBuilder
            {
                DataSource = host,
                InitialCatalog = catalog,
                PersistSecurityInfo = true,
                IntegratedSecurity = true,
                MultipleActiveResultSets = true,

                UserID = "",
                Password = "",
            };

            // assumes a connectionString name in .config of MyDbEntities
            var entityConnectionStringBuilder = new EntityConnectionStringBuilder
            {
                Provider = "System.Data.SqlClient",
                ProviderConnectionString = sqlBuilder.ConnectionString,
                Metadata = "res://*/Models.EsStockDbModel.csdl|res://*/Models.EsStockDbModel.ssdl|res://*/Models.EsStockDbModel.msl",
            };

            return entityConnectionStringBuilder.ConnectionString;
        }
        public static string CreateConnectionString(DataServer server)
        {
            if (server != null)
            {
                var serverCnnectionString = GetServerConnectionString();
                switch (server.Description.ToLower())
                {
                    case "esserver":
                        return serverCnnectionString;
                        break;
                    case "default":
                        return DefaultConnectionString;
                        break;
                    case "local":
                        return LocalhostConnectionString;
                        break;
                    default:
                        if (server == null) { return serverCnnectionString; }
                        string connectionString = server.GetConnectionString();
                        return !string.IsNullOrEmpty(connectionString) ? connectionString : serverCnnectionString;
                        break;
                }
            }
            else
            {
                return GetServerConnectionString();
            }
        }
        #endregion

        #region Converters
        public static ESSharedProducts Convert(Products item)
        {
            if (item == null) return null;
            var exItem = new ESSharedProducts();
            exItem.Id = Guid.NewGuid();
            exItem.OriginalId = item.Id;
            exItem.Code = item.Code;
            exItem.Barcode = item.Barcode;
            exItem.HCDCS = item.HCDCS;
            exItem.Description = item.Description;
            exItem.MeasureOfunitId = item.MeasureOfUnitsId;
            exItem.Note = item.Note;
            exItem.CostPrice = item.CostPrice;
            exItem.OldPrice = item.OldPrice;
            exItem.Price = item.Price;
            exItem.Discount = item.Discount;
            exItem.DealerPrice = item.DealerPrice;
            exItem.DealerDiscount = item.DealerDiscount;
            exItem.MinQuantity = item.MinQuantity;
            exItem.ExpiryDays = item.ExpiryDays;
            exItem.IsEnable = item.IsEnable;
            exItem.BrandId = item.BrandId;
            exItem.EsMemberId = item.EsMemberId;
            exItem.LastModifierId = item.LastModifierId;
            return exItem;
        }

        private static Products Convert(ESSharedProducts item, int userId, int memberId)
        {
            if (item == null) return null;
            var exItem = new Products();
            exItem.Id = Guid.NewGuid();
            exItem.Code = item.Code;
            exItem.Barcode = item.Barcode;
            exItem.HCDCS = item.HCDCS;
            exItem.Description = item.Description;
            exItem.MeasureOfUnitsId = item.MeasureOfunitId;
            exItem.Note = item.Note;
            exItem.CostPrice = item.CostPrice;
            exItem.OldPrice = item.OldPrice;
            exItem.Price = item.Price;
            exItem.Discount = item.Discount;
            exItem.DealerPrice = item.DealerPrice;
            exItem.DealerDiscount = item.DealerDiscount;
            exItem.MinQuantity = item.MinQuantity;
            exItem.ExpiryDays = item.ExpiryDays;
            exItem.IsEnable = item.IsEnable ?? true;
            exItem.BrandId = item.BrandId;
            exItem.BrandId = item.BrandId;
            exItem.EsMemberId = memberId;
            exItem.LastModifierId = userId;
            return exItem;
        }

        #endregion

        #region External methods
        public static bool IsCanCreateLocalDb()
        {
            using (var db = GetDataContext())
            {
                using (var serverDb = GetServerDataContext())
                {
                    try
                    {
                        return !db.EsMembers.Any() && serverDb.EsMembers.Any();
                    }
                    catch (Exception)
                    {
                        return false;
                    }
                }
            }
        }
        public static string GetConnectionString()
        {
            using (var db = GetDataContext())
            {
                return db.Database.Connection.ConnectionString;
            }
        }
        public static bool CheckConnection(string connectionString)
        {
            string error;
            return CheckConnection(connectionString, out error);
        }
        public static bool CheckConnection(string connectionString, out string error)
        {
            error = null;
            try
            {
                using (var db = GetDataContext(connectionString))
                {
                    try
                    {
                        var members = db.EsMembers.ToList();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        //MessageBox.Show(ex.ToString(), "Server Connection Error");
                        //MessageManager.OnMessage(ex.InnerException != null && ex.InnerException.InnerException != null ? ex.InnerException.InnerException.Message : ex.InnerException != null ? ex.InnerException.Message : ex.Message);
                        error = ex.GetBaseException().Message;
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.GetBaseException().Message;
                return false;
            }
        }

        /// <summary>
        /// Download Member Data
        /// </summary>
        /// <param name="syncronizeMode"></param>
        /// <returns></returns>
        public static bool SyncronizeServers(SyncronizeServersMode syncronizeMode)
        {
            var memberId = ApplicationManager.Member.Id;
            switch (syncronizeMode)
            {
                case SyncronizeServersMode.DownloadMemberData:
                    return TryDownloadMemberData(memberId);
                case SyncronizeServersMode.DownloadUserData:
                    return TryDownloadUserData(memberId);
                case SyncronizeServersMode.DownloadBaseData:
                    return TryDownloadMemberBaseData(memberId);
                case SyncronizeServersMode.SyncronizeBaseData:
                    return TrySyncronizeMemberBaseData(memberId);
                case SyncronizeServersMode.None:
                    return false;
                default:
                    return false;
            }
        }

        public static void SyncronizeProducts()
        {
            MessageManager.OnMessage("Տվյալների համաժամանակեցումն սկսված է։", MessageTypeEnum.Success);
            if (TrySyncronizeProducts())
            {
                MessageManager.OnMessage("Տվյալների համաժամանակեցումն ավարտվել է հաջողությամբ է։", MessageTypeEnum.Success);
            }
            else
            {
                MessageManager.OnMessage("Տվյալների համաժամանակեցումը ձախողվել է։", MessageTypeEnum.Warning);
            }

        }

        #region Backup Restore
        public static string BackUpCommand(string databaseName, string fileAddress)
        {
            string command = $"BACKUP DATABASE {databaseName} TO DISK = N'{fileAddress}' WITH INIT,  NAME = N'MyAir-Full Database Backup', SKIP, NOREWIND, NOUNLOAD,  STATS = 10";
            return command;
        }
        public static string RestoreCommand(string databaseName, string fileAddress)
        {
            string command = @"use [master]
                        ALTER DATABASE  " + databaseName + @"
                        SET SINGLE_USER
                        WITH ROLLBACK IMMEDIATE
                        RESTORE DATABASE " + databaseName + @"
                        FROM  DISK = N'" + fileAddress + "'";

            return command;
        }

        public static void BackupDatabase(string backupDir = null)
        {
            string backupFilePath = string.Empty;

            if (string.IsNullOrEmpty(backupDir) || ApplicationManager.Instance.IsServerLocal)
            {
                System.Windows.Forms.SaveFileDialog dialog = new System.Windows.Forms.SaveFileDialog
                {
                    Title = "Backup Database",
                    FileName = $"{ApplicationManager.Member.Id}_{ApplicationManager.Instance.GetDbName()}.besm",
                    RestoreDirectory = true,
                    InitialDirectory = backupDir,
                    Filter = "ES-Market Backup Files (*.besm)|*.besm|SQL Backup Files (*.bak)|*.bak",
                    AddExtension = true
                };

                if (string.IsNullOrEmpty(backupDir) || MessageBox.Show("Դուք ցանկանու՞մ եք ստեղծել կրկնօրինակը հիմնական տեղադիրքում։", "Տվյալների կրկնօրինակի ստեղծում", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.No)
                {
                    if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                }

                backupFilePath = dialog.FileName;
            }
            else
            {
                backupFilePath = Path.Combine(backupDir, $"{ApplicationManager.Member.Id}_{ApplicationManager.Instance.GetDbName()}.besm");
            }

            CreateDatabaseBackupInBackground(backupFilePath, (msg) => { MessageManager.OnMessage(msg); });
        }
        public static void CreateDatabaseBackupInBackground(string backupFilePath, Action<string> onProgress = null)
        {
            string connectionString = GetConnectionString();
            string dbName = ApplicationManager.Instance.GetDbName();

            if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(backupFilePath))
                return;

            new Thread(() =>
            {
                try
                {
                    bool hasError = false;
                    onProgress?.Invoke("Տվյալների կրկնօրինակի ստեղծում...");
                    using (var connection = new SqlConnection(connectionString))
                    {
                        connection.FireInfoMessageEventOnUserErrors = true;
                        connection.InfoMessage += (s, e) =>
                        {

                            foreach (SqlError err in e.Errors)
                            {
                                if (err.Class <= 10)
                                {
                                    // INFO
                                    onProgress?.Invoke(err.Message);
                                }
                                else
                                {
                                    // ERROR
                                    onProgress?.Invoke(err.Message);
                                    hasError = true;
                                }
                            }
                        };

                        using (var command = new SqlCommand("dbo.BackupDatabases", connection))
                        {
                            command.CommandType = CommandType.StoredProcedure;
                            command.Parameters.AddWithValue("@dbname", dbName);
                            command.Parameters.AddWithValue("@filepath", backupFilePath);

                            connection.Open();
                            command.CommandTimeout = 300;
                            command.ExecuteNonQuery();
                        }

                        //var query = $"backup database [{dbname}] to disk = n'{backupfilepath}' with init, stats = 5";
                        //using (var command = new sqlcommand(query, connection))
                        //{
                        //    command.commandtimeout = 0; // important for long backup
                        //    command.executenonquery();
                        //}
                    }

                    if (hasError)
                    {
                        onProgress?.Invoke("Տվյալների կրկնօրինակի ստեղծումն ընդհատվել է:");
                    }
                    else
                    {
                        onProgress?.Invoke("Տվյալների կրկնօրինակի ստեղծումն իրականացվել է հաջողությամբ:");
                    }
                }
                catch (Exception ex)
                {
                    onProgress?.Invoke($"Կրկնօրինակի ստեղծման ընթացքում առաջացել է սխալ։ {ex.Message}");
                }

            }).Start();
        }

        public static bool CreateDatabaseBackup(string backupFilePath, string dbName, ref string errorMessage)
        {
            if (File.Exists(backupFilePath))
            {
                try
                {
                    File.Delete(backupFilePath);
                }
                catch { }
            }
            else
            {
                File.Create(backupFilePath);
            }

            using (var db = GetDataContext())
            {
                using (var ts = new TransactionScope(TransactionScopeOption.Suppress))
                {
                    try
                    {
                        db.Database.UseTransaction(null);
                        db.Database.ExecuteSqlCommand(System.Data.Entity.TransactionalBehavior.DoNotEnsureTransaction, BackUpCommand(dbName, backupFilePath));
                    }
                    catch (Exception ex)
                    {
                        MessageManager.OnMessage(ex.InnerException != null && ex.InnerException.InnerException != null ? ex.InnerException.InnerException.Message : ex.Message);

                        return false;
                    }
                    ts.Complete();
                    return true;
                }
            }
        }

        public static void RestoreDatabase(string dbName, string backupDir = null, Action callback = null)
        {
            System.Windows.Forms.OpenFileDialog dialog = new System.Windows.Forms.OpenFileDialog
            {
                Title = "Restore Database",
                RestoreDirectory = true,
                InitialDirectory = backupDir,
                Filter = "ES-Market Bakup Files (*.besm)|*.besm|SQL Bakup Files (*.bak)|*.bak|All files (*.*)|*.*",
                AddExtension = true
            };
            string filePath = string.Empty;
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;

            filePath = dialog.FileName;

            RestoreDatabaseAsync(dbName, filePath, callback);
        }
        private static void RestoreDatabaseAsync(string dbName, string filePath, Action callback)
        {
            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(connectionString) || string.IsNullOrEmpty(filePath)) return;

            new Thread(() =>
            {
                MessageManager.OnMessage(new MessageModel("Կատարվում է տվյալների վերականգնում:\n", "Տվյալների վերականգնում", MessageTypeEnum.Information));

                using (var connection = new SqlConnection(connectionString))
                {
                    try
                    {
                        connection.Open();

                        using (var command = new SqlCommand("ALTER DATABASE [" + dbName + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE ", connection))
                        {
                            command.ExecuteNonQuery();
                        }

                        using (var command = new SqlCommand("USE MASTER RESTORE DATABASE [" + dbName + "] FROM DISK='" + filePath + "' WITH REPLACE, RECOVERY", connection))
                        {
                            command.CommandTimeout = 180;
                            command.ExecuteNonQuery();
                        }

                        using (var command = new SqlCommand("ALTER DATABASE [" + dbName + "] SET MULTI_USER", connection))
                        {
                            command.CommandTimeout = 60;
                            command.ExecuteNonQuery();
                        }
                        DispatcherWrapper.Instance.BeginInvoke(DispatcherPriority.Send, () =>
                        {
                            MessageManager.OnMessage("Տվյալների վերականգնումը իրականացվել է հաջողությամբ:");

                            callback();
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageManager.OnMessage(new MessageModel("Տվյալների վերականգնումը ձախողվել է:\n" + ex.Message, "Տվյալների վերականգնում", MessageTypeEnum.Error), true);
                    }
                    finally
                    {
                        if (connection != null)
                        {
                            connection.Close();
                        }
                    }
                }
            }).Start();
        }

        public static void CleanData(string personalKey, DateTime toDate, Action callBack)
        {
            //DatabaseManager.ExportActiveProducts();

            string connectionString = GetConnectionString();
            if (string.IsNullOrEmpty(personalKey)) return;

            new Thread(() =>
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    try
                    {
                        string query;

                        // String.Format("BACKUP DATABASE [{0}] TO DISK='{1}'", databaseName, backupFilePath);
                        //List<string> tabels = new List<string>
                        //{
                        //    "AccountingRecords",
                        //    "AccountsReceivable",

                        //    "EsInvoiceItemsArchive", "EsInvoicesArchive",
                        //    "LogForProducts",
                        //    "SaleInCash",

                        //    "StockTakeItems", "StockTake",

                        //    "[mar].[Archived_ProductItems]",

                        //};

                        //string tableNames = tabels.Aggregate((current, next) => current + "," + next) + ",";
                        //var query = $"exec dbo.DeleteRowsFromTables @TableList = N'{tableNames}', @ToDate=N'{toDate}', @memberId = {ApplicationManager.MemberId}";
                        //ExecQuery(query, connection);
                        MessageManager.OnMessage($"Clean data to date {toDate} started.");

                        string tableName;

                        tableName = "AccountsReceivable";
                        query = $"DELETE FROM {tableName} WHERE MemberId = {ApplicationManager.MemberId} AND Date < @date";
                        ExecQuery(query, connection, toDate);

                        tableName = "AccountingRecords";
                        query = $"DELETE FROM {tableName} WHERE MemberId = {ApplicationManager.MemberId} AND RegisterDate < @date";
                        ExecQuery(query, connection, toDate);
                        MessageManager.OnMessage("Clean accountind data completed successfully.");


                        tableName = "LogForProducts";
                        query = $"DELETE FROM {tableName} WHERE MemberId = {ApplicationManager.MemberId} AND Date < @date";
                        ExecQuery(query, connection, toDate);
                        MessageManager.OnMessage("Clean products log completed successfully.");
                        //tableName = "LogForProducts";
                        //query = $"DELETE FROM {tableName} WHERE MemberId = {ApplicationManager.MemberId} AND Date < @date";
                        //ExecQuery(query, connection, toDate);

                        string firstTableName = "SaleInCash";
                        string secondTableName = "Invoices";
                        string fk = "InvoiceId";
                        query = $"DELETE FROM {firstTableName} WHERE {fk} IN (SELECT Id FROM {secondTableName} WHERE MemberId = {ApplicationManager.MemberId} AND Date < @date)";
                        ExecQuery(query, connection, toDate);
                        MessageManager.OnMessage("Clean sale completed successfully.");

                        firstTableName = "[mar].[Archived_ProductItems]";
                        secondTableName = "Invoices";
                        string fk1 = "CreatedInvoiceId";
                        string fk2 = "DeliveryInvoiceId";
                        query = $"DELETE first FROM {firstTableName} AS first JOIN {secondTableName} AS second ON (first.{fk1} = second.Id OR first.{fk2} =  second.Id) WHERE second.MemberId = {ApplicationManager.MemberId} AND second.CreateDate < @date";
                        ExecQuery(query, connection, toDate);
                        MessageManager.OnMessage("Clean product items completed successfully.");

                        firstTableName = "InvoiceItems";
                        secondTableName = "Invoices";
                        fk = "InvoiceId";
                        query = $"DELETE FROM {firstTableName} WHERE {fk} IN (SELECT Id FROM {secondTableName} WHERE MemberId = {ApplicationManager.MemberId} AND CreateDate < @date)";
                        ExecQuery(query, connection, toDate, 600);
                        MessageManager.OnMessage("Clean invoice items completed successfully.");

                        tableName = "Invoices";
                        query = $"DELETE FROM {tableName} WHERE MemberId = {ApplicationManager.MemberId} AND CreateDate < @date";
                        ExecQuery(query, connection, toDate, 600);
                        MessageManager.OnMessage("Clean invoice items completed successfully.");

                        firstTableName = "StockTakeItems";
                        secondTableName = "StockTake";
                        fk = "StockTakeId";
                        query = $"DELETE FROM {firstTableName} WHERE {fk} IN (SELECT Id FROM {secondTableName} WHERE MemberId = {ApplicationManager.MemberId} AND CreateDate < @date)";
                        ExecQuery(query, connection, toDate);

                        tableName = "StockTake";
                        query = $"DELETE FROM {tableName} WHERE MemberId = {ApplicationManager.MemberId} AND CreateDate < @date";
                        ExecQuery(query, connection, toDate);
                        MessageManager.OnMessage("Clean stock takes completed successfully.");
                        try
                        {
                            query = $"exec dbo.ArchiveProductItems_Procedure @memberId = {ApplicationManager.MemberId}";
                            ExecQuery(query, connection);
                        }
                        catch (Exception ex)
                        {
                            MessageManager.OnMessage("Product items archiving failed: " + ex.Message);
                        }

                        MessageManager.OnMessage("Տվյալների մաքրումն իրականացել է հաջողությամբ:");
                        callBack();
                    }
                    catch (Exception ex)
                    {
                        MessageManager.OnMessage(ex.Message);
                    }
                    finally
                    {
                        if (connection != null)
                        {
                            connection.Close();
                        }
                    }
                }
            }).Start();
        }
        private static void ExecQuery(string query, SqlConnection connection, DateTime? date = null, int? timeout = null)
        {
            using (var command = new SqlCommand(query, connection))
            {
                connection.Open();
                command.CommandTimeout = timeout ?? 180;
                if (date != null) command.Parameters.Add("@date", System.Data.SqlDbType.DateTime).Value = date.Value;
                command.ExecuteNonQuery();
                connection.Close();
                connection = null;
            }
        }
        public static void ExportActiveProducts()
        {
            string backupDir = ApplicationManager.Settings.SettingsContainer.MemberSettings.ServerSettings.BackupDir;
            List<ProductModel> products = ProductsManager.GetProducts();
            //ExportManager.ExportToXml(products,Path.Combine(backupDir, "Products.xml"));
        }

        public static async Task<bool> ReassignAsync(EsMemberModel member)
        {
            if (member == null) return false;

            try
            {
                ApplicationManager.Instance.SetProgressValue("migration", 0);
                int batchSize = 100000;

                using (var db = GetDataContext())
                {
                    // EsMember
                    var exMember = db.EsMembers.SingleOrDefault(m => m.Id == member.Id);

                    if (exMember == null)
                    {
                        db.EsMembers.Add(new EsMembers()
                        {
                            Id = member.Id,
                            Name = member.Name,
                            ContractNumber = member.ContractNumber
                        });
                    }
                    else
                    {
                        exMember.Name = member.Name;
                        exMember.ContractNumber = member.ContractNumber;
                    }

                    db.SaveChanges();
                }
                ApplicationManager.Instance.SetProgressValue("migration", 1);

                var memberId = ApplicationManager.MemberId;

                // AccountingPlan - hasnt member Id

                // AccountingRecords
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE AccountingRecords SET MemberId = {member.Id} WHERE MemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        db.Database.ExecuteSqlCommand(query);
                        //transaction.Commit();

                        //var accountingRecords = db.AccountingRecords.Where(x => x.MemberId == memberId).ToList();
                        //foreach (var accountingRecord in accountingRecords)
                        //{
                        //    accountingRecord.MemberId = member.Id;
                        //}
                        //db.SaveChanges();
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 12);

                // AccountsReceivable
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE AccountsReceivable SET MemberId = {member.Id} WHERE MemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        db.Database.ExecuteSqlCommand(query);
                        //transaction.Commit();

                        //var accountsReceivables = db.AccountsReceivable.Where(x => x.MemberId == memberId).ToList();
                        //foreach (var accountsReceivable in accountsReceivables)
                        //{
                        //    accountsReceivable.MemberId = member.Id;
                        //}

                        //db.SaveChanges();
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 13);

                // Brands - hasnt member Id

                using (var db = GetDataContext())
                {
                    // CashDesk
                    string query = $"UPDATE CashDesk SET MemberId = {member.Id} WHERE MemberId={memberId}";
                    db.Database.CommandTimeout = 300;
                    db.Database.ExecuteSqlCommand(query);

                    //var cashDesks = db.CashDesk.Where(x => x.MemberId == memberId).ToList();
                    //foreach (var cashDesk in cashDesks)
                    //{
                    //    cashDesk.MemberId = member.Id;
                    //}

                    // Categories - hasnt member Id

                    // EsDefaults
                    query = $"UPDATE EsDefaults SET MemberId = {member.Id} WHERE MemberId={memberId}";
                    db.Database.CommandTimeout = 300;
                    db.Database.ExecuteSqlCommand(query);

                    //var defaults = db.EsDefaults.Where(x => x.MemberId == memberId).ToList();
                    //foreach (var defaultItem in defaults)
                    //{
                    //    defaultItem.MemberId = member.Id;
                    //}

                    // EsStock
                    query = $"UPDATE EsStock SET EsMemberId = {member.Id} WHERE EsMemberId={memberId}";
                    db.Database.CommandTimeout = 300;
                    db.Database.ExecuteSqlCommand(query);

                    //var stocks = db.EsStock.Where(x => x.EsMemberId == memberId).ToList();
                    //foreach (var stockItem in stocks)
                    //{
                    //    stockItem.EsMemberId = member.Id;
                    //}

                    //db.SaveChanges();
                }
                ApplicationManager.Instance.SetProgressValue("migration", 20);
                //GC.Collect();
                //GC.WaitForPendingFinalizers();

                // Invoices
                bool moreRows = true;

                // ADO.NET
                //var connectionString = ApplicationManager.Instance.GetSqlConnectionString();
                //if (string.IsNullOrEmpty(connectionString))
                //{
                //    return false;
                //}

                //using (SqlConnection connection = new SqlConnection(connectionString))
                //{
                //    connection.Open();
                while (moreRows)
                {
                    //        string sql = $@"
                    //                        WITH cte AS (
                    //                            SELECT TOP (@batchSize) *
                    //                            FROM Invoices
                    //                            WHERE MemberId = @oldMemberId
                    //                            ORDER BY Id -- make sure you have a clustered key to order
                    //                        )
                    //                        UPDATE cte
                    //                        SET MemberId = @newMemberId;
                    //                       ";

                    //        using (SqlCommand cmd = new SqlCommand(sql, connection))
                    //        {
                    //            cmd.CommandTimeout = 300;
                    //            cmd.Parameters.AddWithValue("@batchSize", batchSize);
                    //            cmd.Parameters.AddWithValue("@oldMemberId", memberId); // old value
                    //            cmd.Parameters.AddWithValue("@newMemberId", member.Id); // new value

                    //            moreRows = cmd.ExecuteNonQuery() > 0;
                    //        }

                    //    }

                    //    connection.Close();

                    using (var db = GetDataContext())
                    {
                        //using (var transaction = db.Database.BeginTransaction())
                        {
                            string query = $@"
                                            UPDATE TOP ({batchSize}) Invoices 
                                            SET MemberId = @newMemberId 
                                            WHERE MemberId = @oldMemberId";
                            db.Database.CommandTimeout = 300;

                            var rowsAffected = db.Database.ExecuteSqlCommand(
                                query,
                                new SqlParameter("@batchSize", batchSize),
                                new SqlParameter("@newMemberId", member.Id),
                                new SqlParameter("@oldMemberId", memberId)
                            );
                            moreRows = rowsAffected > 0;

                            //GC.Collect();
                            //GC.WaitForPendingFinalizers();

                            //transaction.Commit();                        
                        }
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 30);

                // LogForProducts
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE LogForProducts SET MemberId = {member.Id} WHERE MemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                        //transaction.Commit();                        
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 35);

                // MembersBrands
                using (var db = GetDataContext())
                {
                    string query = $"UPDATE MembersBrands SET MemberId = {member.Id} WHERE MemberId={memberId}";
                    db.Database.CommandTimeout = 300;
                    db.Database.ExecuteSqlCommand(query);
                }
                ApplicationManager.Instance.SetProgressValue("migration", 40);

                // MemberUsersRoles
                using (var db = GetDataContext())
                {
                    string query = $"UPDATE MemberUsersRoles SET MemberId = {member.Id} WHERE MemberId={memberId}";
                    db.Database.CommandTimeout = 300;
                    db.Database.ExecuteSqlCommand(query);
                }
                ApplicationManager.Instance.SetProgressValue("migration", 41);

                // Partners
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE Partners SET EsMemberId = {member.Id} WHERE EsMemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 45);

                // ProductCategories
                using (var db = GetDataContext())
                {
                    string query = $"UPDATE ProductCategories SET MemberId = {member.Id} WHERE MemberId={memberId}";
                    db.Database.CommandTimeout = 300;
                    db.Database.ExecuteSqlCommand(query);
                }
                ApplicationManager.Instance.SetProgressValue("migration", 50);

                // ProductItems
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE ProductItems SET MemberId = {member.Id} WHERE MemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 60);

                // ProductKeys
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE ProductKeys SET MemberId = {member.Id} WHERE MemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                        //transaction.Commit();

                        //var items = db.ProductKeys.Where(x => x.MemberId == memberId).ToList();
                        //foreach (var item in items)
                        //{
                        //    item.MemberId = member.Id;
                        //}

                        //db.SaveChanges();
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 65);

                // ProductOrder
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE ProductOrder SET EsMemberId = {member.Id} WHERE EsMemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                        //transaction.Commit();

                        //var items = db.ProductOrder.Where(x => x.EsMemberId == memberId).ToList();
                        //foreach (var item in items)
                        //{
                        //    item.EsMemberId = member.Id;
                        //}

                        //db.SaveChanges();
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 70);

                // Products
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE Products SET EsMemberId = {member.Id} WHERE EsMemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                        //transaction.Commit();

                        //var items = db.Products.Where(x => x.EsMemberId == memberId).ToList();
                        //foreach (var item in items)
                        //{
                        //    item.EsMemberId = member.Id;
                        //}

                        //db.SaveChanges();
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 80);

                // StockTake
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE StockTake SET MemberId = {member.Id} WHERE MemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                        //transaction.Commit();

                        //var items = db.StockTake.Where(x => x.MemberId == memberId).ToList();
                        //foreach (var item in items)
                        //{
                        //    item.MemberId = member.Id;
                        //}

                        //db.SaveChanges();
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 85);

                // Archived_ProductItems
                using (var db = GetDataContext())
                {
                    //using (var transaction = db.Database.BeginTransaction())
                    {
                        string query = $"UPDATE mar.Archived_ProductItems SET MemberId = {member.Id} WHERE MemberId={memberId}";
                        db.Database.CommandTimeout = 300;
                        while (true)
                        {
                            var count = db.Database.ExecuteSqlCommand(query, new SqlParameter("@batchSize", batchSize));
                            if (count == 0) break;
                        }
                        //transaction.Commit();

                        //var items = db.Archived_ProductItems.Where(x => x.MemberId == memberId).ToList();
                        //foreach (var item in items)
                        //{
                        //    item.MemberId = member.Id;
                        //}

                        //db.SaveChanges();
                    }
                }
                ApplicationManager.Instance.SetProgressValue("migration", 95);

                // EsMember                 
                using (var db = GetDataContext())
                {
                    var exMember = db.EsMembers.Single(m => m.Id == memberId);
                    db.EsMembers.Remove(exMember);
                    db.SaveChanges();
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageManager.OnMessage(ex.Message);
                return false;
            }
            finally
            {
                ApplicationManager.Instance.SetProgressValue("migration", 100);
            }
        }
        #endregion Backup Restore
        #endregion

        #region Internal methods
        private static bool TryDownloadMemberData(int memberId)
        {
            var server = SelectItemsManager.SelectServer(DataServerSettings.GetDataServers());
            if (server == null) return false;
            using (var db = GetDataContext(CreateConnectionString(server)))
            {
                var dbServer = GetServerDataContext();
                try
                {
                    #region Download Member Data
                    var memberOnServer = dbServer.EsMembers.SingleOrDefault(s => s.Id == memberId);
                    if (memberOnServer == null) return false;
                    var exMember = db.EsMembers.SingleOrDefault(s => s.Id == memberOnServer.Id);
                    if (exMember == null)
                    {
                        exMember = new EsMembers { Id = memberId };
                        db.EsMembers.Add(exMember);
                    }
                    exMember.Name = memberOnServer.Name;
                    exMember.ContractNumber = memberOnServer.ContractNumber;

                    db.SaveChanges();
                    #endregion
                }
                catch (Exception)
                {
                    return false;
                }
                dbServer.Dispose();
                return true;
            }
        }
        private static bool TryDownloadUserData(int memberId)
        {
            var server = SelectItemsManager.SelectServer(DataServerSettings.GetDataServers());
            if (server == null) return false;
            using (var db = GetDataContext(CreateConnectionString(server)))
            {
                var dbServer = GetServerDataContext();
                try
                {
                    #region Download User Data
                    var usersOnServer = dbServer.MemberUsersRoles.Where(s => s.MemberId == memberId).Select(s => s.EsUsers).Distinct();
                    foreach (var userOnServer in usersOnServer)
                    {
                        var exUser = db.EsUsers.SingleOrDefault(s => s.UserId == userOnServer.UserId);
                        if (exUser == null)
                        {
                            exUser = new EsUsers
                            {
                                UserId = userOnServer.UserId
                            };
                            db.EsUsers.Add(exUser);
                        }
                        exUser.UserName = userOnServer.UserName;
                        exUser.Password = userOnServer.Password;
                        exUser.Mobile = userOnServer.Mobile;
                        exUser.Email = userOnServer.Email;
                        exUser.EssClubId = userOnServer.EssClubId;
                        exUser.LastActivityDate = userOnServer.LastActivityDate;
                        exUser.IsActive = userOnServer.IsActive;
                    }
                    db.SaveChanges();
                    #endregion
                    #region Download User roles
                    var membersRoles = dbServer.MembersRoles;
                    foreach (var item in membersRoles)
                    {
                        var exMembersRole = db.MembersRoles.SingleOrDefault(s => s.Id == item.Id);
                        if (exMembersRole == null)
                        {
                            exMembersRole = new MembersRoles
                            {
                                Id = item.Id,
                                Description = item.Description,
                                RoleName = item.RoleName
                            };
                            db.MembersRoles.Add(exMembersRole);
                        }
                        else
                        {
                            exMembersRole.Description = item.Description;
                            exMembersRole.RoleName = item.RoleName;
                        }
                    }
                    db.SaveChanges();
                    #endregion
                    #region Download user member role
                    var membersUsersRolesOnServer = dbServer.MemberUsersRoles.Where(s => s.MemberId == memberId);
                    foreach (var item in membersUsersRolesOnServer)
                    {
                        if (db.MemberUsersRoles.Any(s =>
                                    s.MemberId == item.MemberId && s.MemberRoleId == item.MemberRoleId &&
                                    s.EsUserId == item.EsUserId))
                        {
                            continue;
                        }
                        db.MemberUsersRoles.Add(new MemberUsersRoles()
                        {
                            Id = item.Id,
                            EsUserId = item.EsUserId,
                            MemberRoleId = item.MemberRoleId,
                            MemberId = item.MemberId
                        });
                    }
                    db.SaveChanges();
                    #endregion
                }
                catch (Exception)
                {
                    return false;
                }
                dbServer.Dispose();
                MessageManager.OnMessage("Օգտագործողների տեսակները բեռնվել են հաջողությամբ:");

                return true;
            }
        }
        private static bool TryDownloadMemberBaseData(int memberId)
        {
            using (var db = GetDataContext())
            {
                var dbServer = GetServerDataContext();
                try
                {
                    #region Download AccountingPlan
                    var accountingPlans = dbServer.AccountingPlan;
                    foreach (var item in accountingPlans)
                    {
                        var exItem = db.AccountingPlan.SingleOrDefault(s => s.Id == item.Id);
                        if (exItem == null)
                        {
                            db.AccountingPlan.Add(item);
                        }
                        else
                        {
                            continue;
                            exItem.DebitId = item.DebitId;
                            exItem.CreditId = item.CreditId;
                        }
                    }
                    db.SaveChanges();
                    MessageManager.OnMessage("Հաշվառման պլանը բեռնվել է հաջողությամբ:");
                    #endregion Download AccountingPlan

                    #region Download Invoice types
                    MessageManager.OnMessage("Downloading invoices data");

                    var invoiceTypes = dbServer.EsInvoiceTypes.ToList();
                    foreach (var item in invoiceTypes)
                    {
                        var exItem = db.EsInvoiceTypes.FirstOrDefault(s => s.Id == item.Id);
                        if (exItem == null)
                        {
                            exItem = new EsInvoiceTypes
                            {
                                Id = item.Id,
                                Name = item.Name,
                                Description = item.Description
                            };

                            db.EsInvoiceTypes.Add(exItem);
                            db.SaveChanges();
                        }
                    }

                    MessageManager.OnMessage("Ապրանքագրերի տեսակները բեռնվել են հաջողությամբ:");
                    #endregion Download Invoice types

                    #region Download Partner types
                    MessageManager.OnMessage("Downloading partners data");

                    var partnerTypes = dbServer.EsPartnersTypes.ToList();
                    foreach (var item in partnerTypes)
                    {
                        var exItem = db.EsPartnersTypes.SingleOrDefault(s => s.Id == item.Id);
                        if (exItem == null)
                        {
                            var partnerType = new EsPartnersTypes
                            {
                                Id = item.Id,
                                Description = item.Description
                            };
                            db.EsPartnersTypes.Add(partnerType);
                        }
                    }
                    db.SaveChanges();
                    MessageManager.OnMessage("Պատվիրատուների տեսակները բեռնվել են հաջողությամբ:");
                    #endregion Download Partner types

                    #region Download Roles
                    var roles = dbServer.MembersRoles;
                    foreach (var item in roles)
                    {
                        var exItem = db.MembersRoles.SingleOrDefault(s => s.Id == item.Id);
                        if (exItem == null)
                        {
                            exItem = new MembersRoles
                            {
                                Id = item.Id,
                                Description = item.Description,
                                RoleName = item.RoleName
                            };
                            db.MembersRoles.Add(exItem);
                        }
                        else
                        {
                            exItem.RoleName = item.RoleName;
                            exItem.Description = item.Description;
                        }
                    }
                    db.SaveChanges();
                    #endregion Download roles

                    #region Update mesure of units of products
                    var measureOfUnits = dbServer.EsmMeasureOfUnits;
                    foreach (var item in measureOfUnits)
                    {
                        var exItem = db.EsmMeasureOfUnits.SingleOrDefault(s => s.Id == item.Id);
                        if (exItem == null)
                        {
                            exItem = new EsmMeasureOfUnits
                            {
                                Id = item.Id,
                                Code = item.Code,
                                Name = item.Name,
                                Ratio = item.Ratio,
                                IsWeight = item.IsWeight,
                                GroupId = item.GroupId,
                                DisplayOrder = item.DisplayOrder
                            };
                            db.EsmMeasureOfUnits.Add(exItem);
                        }
                        else
                        {
                            exItem.Code = item.Code;
                            exItem.Name = item.Name;
                            exItem.Ratio = item.Ratio;
                            exItem.IsWeight = item.IsWeight;
                            exItem.GroupId = item.GroupId;
                            exItem.DisplayOrder = item.DisplayOrder;
                        }
                    }
                    db.SaveChanges();

                    #endregion Update mesure of units of products
                }
                catch (Exception ex)
                {
                    MessageManager.OnMessage(ex.InnerException != null && ex.InnerException.InnerException != null ? ex.InnerException.InnerException.Message : ex.Message, MessageTypeEnum.Warning);
                    return false;
                }
                dbServer.Dispose();
                return true;
            }
        }
        private static bool TrySyncronizeMemberBaseData(int memberId)
        {
            using (var db = GetDataContext())
            {
                var dbServer = GetServerDataContext();
                try
                {
                    #region Syncronize User Data
                    var users = db.EsUsers;
                    var usersOnServer = dbServer.EsUsers;
                    foreach (var user in users)
                    {
                        var userOnServer = usersOnServer.SingleOrDefault(s => s.UserId == user.UserId);
                        if (userOnServer == null)
                        {
                            // ToDo
                            continue;
                        }
                        if (user.LastActivityDate == userOnServer.LastActivityDate)
                        {
                            continue;
                        }
                        if (user.LastActivityDate > userOnServer.LastActivityDate)
                        {
                            userOnServer.UserName = user.UserName;
                            userOnServer.Password = user.Password;
                            userOnServer.Email = user.Email;
                            userOnServer.Mobile = user.Mobile;
                            userOnServer.LastActivityDate = user.LastActivityDate;
                            userOnServer.EssClubId = user.EssClubId;
                        }
                        else
                        {
                            user.UserName = userOnServer.UserName;
                            user.Password = userOnServer.Password;
                            user.Email = userOnServer.Email;
                            user.Mobile = userOnServer.Mobile;
                            user.IsActive = userOnServer.IsActive;
                            user.LastActivityDate = userOnServer.LastActivityDate;
                            user.EssClubId = userOnServer.EssClubId;
                        }
                    }
                    dbServer.SaveChanges();
                    db.SaveChanges();
                    #endregion

                    #region Syncronize user member role

                    var memberRolesOnServer = dbServer.MembersRoles.ToList();
                    var memberRoles = db.MembersRoles.ToDictionary(x => x.Id);

                    foreach (var serverRole in memberRolesOnServer)
                    {
                        if (memberRoles.TryGetValue(serverRole.Id, out var localRole))
                        {
                            localRole.Id = serverRole.Id;
                            localRole.RoleName = serverRole.RoleName;
                            localRole.Description = serverRole.Description;
                        }
                        else
                        {
                            db.MembersRoles.Add(new MembersRoles
                            {
                                Id = serverRole.Id,
                                RoleName = serverRole.RoleName,
                                Description = serverRole.Description,
                                // Copy other properties
                            });
                        }
                    }

                    // Delete removed roles
                    var serverIds = new HashSet<int>(memberRolesOnServer.Select(x => x.Id));

                    foreach (var localRole in memberRoles.Values)
                    {
                        if (!serverIds.Contains(localRole.Id))
                        {
                            db.MembersRoles.Remove(localRole);
                        }
                    }

                    db.SaveChanges();

                    //foreach (var user in users)
                    //{
                    //    var userOnServer = usersOnServer.SingleOrDefault(s => s.UserId == user.UserId);
                    //    if (userOnServer == null)
                    //    {
                    //        // ToDo
                    //        continue;
                    //    }
                    //    var exUser = user;
                    //    var membersUsersRoles = db.MemberUsersRoles.Where(s => s.MemberId == memberId && s.EsUserId == exUser.UserId);
                    //    var membersUsersRolesOnServer = dbServer.MemberUsersRoles.Where(s => s.MemberId == memberId && s.EsUserId == exUser.UserId);
                    //    if (user.LastActivityDate > userOnServer.LastActivityDate)
                    //    {
                    //        foreach (var itemForRemove in membersUsersRolesOnServer)
                    //        {
                    //            dbServer.MemberUsersRoles.Remove(itemForRemove);
                    //        }
                    //        foreach (var itemForInsert in membersUsersRoles)
                    //        {
                    //            dbServer.MemberUsersRoles.Add(new MemberUsersRoles()
                    //            {
                    //                Id = itemForInsert.Id,
                    //                EsUserId = itemForInsert.EsUserId,
                    //                MemberRoleId = itemForInsert.MemberRoleId,
                    //                MemberId = itemForInsert.MemberId
                    //            });
                    //        }
                    //    }
                    //    else
                    //    {
                    //        foreach (var itemForRemove in membersUsersRoles)
                    //        {
                    //            db.MemberUsersRoles.Remove(itemForRemove);
                    //        }
                    //        foreach (var itemForInsert in membersUsersRolesOnServer)
                    //        {
                    //            db.MemberUsersRoles.Add(new MemberUsersRoles()
                    //            {
                    //                Id = itemForInsert.Id,
                    //                EsUserId = itemForInsert.EsUserId,
                    //                MemberRoleId = itemForInsert.MemberRoleId,
                    //                MemberId = itemForInsert.MemberId
                    //            });
                    //        }
                    //    }
                    //}
                    //db.SaveChanges();
                    #endregion

                    //Disabled
                    #region Syncronize CashDesks
                    //var cashDesks = dbServer.CashDesk.Where(s => s.MemberId == memberId);
                    //foreach (var item in cashDesks)
                    //{
                    //    var exCashDesk = db.CashDesk.SingleOrDefault(s => s.Id == item.Id);
                    //    if (exCashDesk == null)
                    //    {
                    //        db.CashDesk.Add(new CashDesk
                    //        {
                    //            Id = item.Id,
                    //            MemberId = item.MemberId,
                    //            Total = item.Total,
                    //            Name = item.Name,
                    //            Description = item.Description,
                    //            Notes = item.Notes,
                    //            IsCash = item.IsCash,
                    //            IsActive = item.IsActive,
                    //        });
                    //    }
                    //    else
                    //    {
                    //        // ToDo
                    //        exCashDesk.MemberId = item.MemberId;
                    //        //exCashDesk.Total = item.Total;
                    //        exCashDesk.Name = item.Name;
                    //        exCashDesk.Description = item.Description;
                    //        exCashDesk.Notes = item.Notes;
                    //        exCashDesk.IsCash = item.IsCash;
                    //        exCashDesk.IsActive = item.IsActive;
                    //    }

                    //}
                    //db.SaveChanges();
                    #endregion

                    //Disabled
                    #region Syncronize stocks
                    //var stocks = dbServer.EsStock.Where(s => s.EsMemberId == memberId);
                    //foreach (var item in stocks)
                    //{
                    //    var exStock = db.EsStock.SingleOrDefault(s => s.Id == item.Id);
                    //    if (exStock == null)
                    //    {
                    //        //todo exception on adding new stock
                    //        db.EsStock.Add(new EsStock()
                    //        {
                    //            Id = item.Id,
                    //            ParentStockId = item.ParentStockId,
                    //            StorekeeperId = item.StorekeeperId,
                    //            Name = item.Name,
                    //            Description = item.Description,
                    //            Address = item.Address,
                    //            SpecialCode = item.SpecialCode,
                    //            IsEnable = item.IsEnable,
                    //            EsMemberId = item.EsMemberId
                    //        });
                    //    }
                    //    else
                    //    {
                    //        // ToDo
                    //        exStock.ParentStockId = item.ParentStockId;
                    //        exStock.StorekeeperId = item.StorekeeperId;
                    //        exStock.Name = item.Name;
                    //        exStock.Description = item.Description;
                    //        exStock.Address = item.Address;
                    //        exStock.SpecialCode = item.SpecialCode;
                    //        exStock.IsEnable = item.IsEnable;
                    //        exStock.EsMemberId = item.EsMemberId;
                    //    }
                    //}
                    //db.SaveChanges();
                    #endregion

                    //Disabled
                    #region Syncronize Default data
                    //var defaults = dbServer.EsDefaults.Where(s => s.MemberId == memberId);
                    //foreach (var item in defaults)
                    //{
                    //    var exDefault = db.EsDefaults.SingleOrDefault(s => s.Id == item.Id);
                    //    if (exDefault == null)
                    //    {
                    //        db.EsDefaults.Add(new EsDefaults()
                    //        {
                    //            Id = item.Id,
                    //            MemberId = item.MemberId,
                    //            Control = item.Control,
                    //            ValueInGuid = item.ValueInGuid,
                    //            ValueInLong = item.ValueInLong
                    //        });
                    //    }
                    //    else
                    //    {
                    //        exDefault.MemberId = item.MemberId;
                    //        exDefault.Control = item.Control;
                    //        exDefault.ValueInGuid = item.ValueInGuid;
                    //        exDefault.ValueInLong = item.ValueInLong;

                    //    }
                    //}
                    //db.SaveChanges();
                    #endregion
                }
                catch (Exception ex)
                {
                    MessageManager.OnMessage(ex.InnerException != null && ex.InnerException.InnerException != null ? ex.InnerException.InnerException.Message : ex.Message, MessageTypeEnum.Warning);
                    return false;
                }
                dbServer.Dispose();
                MessageManager.OnMessage("Սերվերի համաժամանակեցումն իրականացել է հաջողությամբ:");
                return true;
            }
        }
        private static bool TrySyncronizeProducts()
        {
            using (var db = GetDataContext())
            {
                var dbServer = GetServerDataContext();
                try
                {
                    var products = db.Products;
                    var members = db.EsMembers.ToList();
                    foreach (var product in products)
                    {
                        if (string.IsNullOrEmpty(product.Barcode) || dbServer.ESSharedProducts.Any(s => s.OriginalId == product.Id))
                        {
                            continue;
                        }
                        dbServer.ESSharedProducts.Add(Convert(product));
                    }
                    dbServer.SaveChanges();
                }
                catch (Exception)
                {
                    return false;
                }
                dbServer.Dispose();
                return true;
            }
        }


        public async static void RemoveStockes(string progressKey)
        {
            ApplicationManager.SetProgress(progressKey, 0);
            MessageManager.OnMessage("Պահեստների հեռացման նախապատրաստում...");

            int memberId = ApplicationManager.MemberId;

            var stocks = SelectItemsManager.SelectStocks(StockManager.GetAllStocks().Where(s => !s.IsEnable).ToList(), true);
            if (stocks == null || stocks.Count == 0)
            {
                MessageManager.OnMessage(new MessageModel("Գործողության դադարեցում: Հեռացման ենթակա պահեստ առկա չէ: Հեռացման համար ընտրել պասիվ պահեստ:", MessageTypeEnum.Warning));
                ApplicationManager.RemoveProgress("progressKey");
                return;
            }

            MessageManager.OnMessage("Հեռացվող ապրանքների նախապատրաստում...");
            List<short> stockIds = stocks.Select(s => s.Id).ToList();
            List<Guid> productIds = null;
            try
            {
                using (var db = GetDataContext())
                {
                    productIds = db.ProductItems
                            .Where(pi => pi.MemberId == memberId && pi.Quantity > 0 && pi.StockId.HasValue)
                            .GroupBy(pi => pi.ProductId)
                            .Where(g => g.Any(x => stockIds.Contains(x.StockId.Value)) && g.Any(x => !stockIds.Contains(x.StockId.Value)))
                            .Select(g => g.Key)
                            .ToList();

                    if (productIds.Count > 0)
                    {
                        MessageManager.OnMessage(new MessageModel($"Ապրանքների հեռացում հնարավոր: Թվով {productIds.Count} ապրանքատեսակներ առկա են նաև այլ պահեստներում:", MessageTypeEnum.Warning));
                        var result = MessageBox.Show($"Թվով {productIds.Count} ապրանքատեսակներ առկա են նաև այլ պահեստներում: Ցանկանու՞մ եք ցուցադրել այդ ապրանաքատեակները և դադարեցնել պահեստների հեռացումը:", "Պահեստների հեռացում", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

                        if (result != MessageBoxResult.No)
                        {
                            if (result == MessageBoxResult.Yes)
                            {
                                List<ProductModel> products = ApplicationManager.CashManager.GetProducts().Where(s => productIds.Contains(s.Id)).ToList();
                                foreach (var product in products)
                                {
                                    MessageManager.OnMessage(new MessageModel($"{product.Code} {product.Description}"));
                                }
                            }

                            MessageManager.OnMessage("Գործողությունը դադարեցված է: Որոշ ապրանքատեսակներ առկա են նաև այլ պահեստներում:");
                            ApplicationManager.RemoveProgress(progressKey);
                            return;
                        }
                    }

                    productIds = db.ProductItems
                        .Where(pi => pi.MemberId == memberId && pi.StockId.HasValue && stockIds.Contains(pi.StockId.Value))
                        .GroupBy(pi => pi.ProductId)
                        .Where(g => g.All(x => x.StockId == null || stockIds.Contains(x.StockId.Value)))
                        .Select(g => g.Key)
                        .ToList();

                    MessageManager.OnMessage($"Պատրաստ է հեռացման թվով {productIds.Count} ապրանքատեսակ:");

                    ApplicationManager.SetProgress(progressKey, 1);
                }

                bool taskResult = await Task.Run(() => RemoveStockesAsync(stocks, progressKey));

                if (taskResult)
                { MessageManager.OnMessage($"{DateTime.Now} Պահեստների հեռացումը կատարված է հաջողությամբ:"); }
                else
                { MessageManager.OnMessage($"{DateTime.Now} Պահեստների հեռացումը ձախողվել է:", MessageTypeEnum.Error); }
            }
            catch (Exception ex)
            {
                MessageManager.OnMessage($"{DateTime.Now} Պահեստների հեռացումը ձախողվել է: {ex.ToString()}", MessageTypeEnum.Error);
            }
            finally
            {
                ApplicationManager.Instance.SetProgressValue(progressKey, 100);
            }
        }

        private async static Task<bool> RemoveStockesAsync(List<StockModel> stocks, string progressKey)
        {
            int memberId = ApplicationManager.MemberId;
            int progressValue = 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            try
            {
                for (var i = 0; i < stocks.Count; i++)
                {
                    StockModel stock = stocks[i];
                    MessageManager.OnMessage($"{DateTime.Now} Հեռացվում է պահեստը: {stock.Name}");
                    ApplicationManager.SetProgress(progressKey, progressValue);

                    // AccountingRecords
                    using (var db = GetDataContext())
                    {
                        // !216 - 521 Register in AccountingRecoords Accounting Receivable
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            //string idList = string.Join(",", accountingRecordIds.Select(id => $"'{id}'"));
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND DebitLongId = @StockId 
                                                                AND Credit=@CreditPlan",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.Purchase),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.PurchasePayables),
                                        new SqlParameter("@StockId", stock.Id));

                            transaction.Commit();
                        }

                        // !251 - 221 Register in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND DebitLongId = @StockId 
                                                                AND Credit=@CreditPlan",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.Purchase),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.Purchase),
                                        new SqlParameter("@StockId", stock.Id));

                            transaction.Commit();
                        }

                        // !714 - 216 Register cost price in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId 
                                                                AND Debit = @DebitPlan 
                                                                AND DebitLongId = @StockId 
                                                                AND Credit=@CreditPlan",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.OtherOperationalExpenses),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.Purchase),
                                        new SqlParameter("@StockId", stock.Id));

                            transaction.Commit();
                        }

                        // !711 - 216 Register cost price in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId 
                                                                AND Debit = @DebitPlan 
                                                                AND DebitLongId = @StockId 
                                                                AND Credit=@CreditPlan",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.CostPrice),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.Purchase),
                                        new SqlParameter("@StockId", stock.Id));

                            transaction.Commit();
                        }

                        // !216 - 216 Register cost price in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId 
                                                                AND Debit = @DebitPlan 
                                                                AND Credit=@CreditPlan
                                                                AND DebitLongId = @StockId",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.Purchase),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.Purchase),
                                        new SqlParameter("@StockId", stock.Id));

                            transaction.Commit();
                        }
                    }
                    progressValue += 1;
                    ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                    //Stock Take
                    using (var db = GetDataContext())
                    {
                        using (var tran = db.Database.BeginTransaction())
                        {
                            db.Database.ExecuteSqlCommand(@"
                                                            DELETE sti
                                                            FROM StockTakeItems sti
                                                            INNER JOIN StockTake st ON st.Id = sti.StockTakeId
                                                            WHERE st.MemberId = @MemberId
                                                              AND st.StockId IS NOT NULL
                                                              AND st.StockId = @StockId",
                                new SqlParameter("@MemberId", memberId),
                                new SqlParameter("@StockId", stock.Id)
                            );

                            db.Database.ExecuteSqlCommand(@"
                                                            DELETE st
                                                            FROM StockTake st
                                                            WHERE st.MemberId = @MemberId
                                                              AND st.StockId IS NOT NULL
                                                              AND st.StockId = @StockId",
                                new SqlParameter("@MemberId", memberId),
                                new SqlParameter("@StockId", stock.Id)
                            );

                            tran.Commit();
                        }
                    }
                    progressValue += 2;
                    ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                    // Remove invoices
                    RemoveInvoices(stock, progressKey, progressValue);

                    // Remove Archived product items
                    using (var db = GetDataContext())
                    {
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            string query = $"DELETE FROM {"mar.Archived_ProductItems"} WHERE MemberId={memberId} AND StockId = {stock.Id}";
                            db.Database.CommandTimeout = 300;
                            var count = db.Database.ExecuteSqlCommand(query);

                            transaction.Commit();
                        }

                        using (var transaction = db.Database.BeginTransaction())
                        {
                            string query = $"DELETE FROM {"ProductItems"} WHERE MemberId={memberId} AND StockId = {stock.Id}";
                            db.Database.CommandTimeout = 300;
                            var count = db.Database.ExecuteSqlCommand(query);

                            transaction.Commit();
                        }
                    }
                    progressValue += 1;
                    ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                    // Remove stock
                    using (var db = GetDataContext())
                    {
                        var exStock = db.EsStock.SingleOrDefault(s => s.Id == stock.Id);
                        if (exStock != null)
                        {
                            db.EsStock.Remove(exStock);
                            db.SaveChanges();
                        }
                    }

                    progressValue = 100 * (i + 1) / stocks.Count;
                    ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageManager.OnMessage($"Պահեստների հեռացումը ձախողվել է: {ex.ToString()}", MessageTypeEnum.Error);
                return false;
            }
        }

        private static void RemoveInvoices(StockModel stock, string progressKey, int progressValue)
        {
            int memberId = ApplicationManager.MemberId;

            // Set ToStockId and FromStockId to NULL in Invoices
            using (var db = GetDataContext())
            {
                db.Database.CommandTimeout = 0;
                db.Database.ExecuteSqlCommand(@"UPDATE Invoices
                                                SET FromStockId = NULL
                                                WHERE InvoiceTypeId = 2 AND MemberId = @MemberId;",
                new SqlParameter("@MemberId", memberId));
            }
            progressValue += 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            using (var db = GetDataContext())
            {

                db.Database.CommandTimeout = 0;
                db.Database.ExecuteSqlCommand(@"WHILE 1 = 1 
                                                BEGIN 
                                                    DELETE TOP (10000) ii 
                                                    FROM InvoiceItems ii 
                                                    INNER JOIN Invoices i ON i.Id = ii.InvoiceId
                                                    WHERE i.MemberId = @MemberId
                                                            AND ( i.ToStockId = @StockId OR i.FromStockId = @StockId );
                                                    IF @@ROWCOUNT = 0 
                                                        BREAK;
                                                END",
                new SqlParameter("@StockId", stock.Id),
                new SqlParameter("@MemberId", memberId));

            }
            progressValue += 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            // Remove InvoiceItems for ProductItems in the stock
            using (var db = GetDataContext())
            {
                db.Database.CommandTimeout = 0;
                db.Database.ExecuteSqlCommand(@"
                                                WHILE 1 = 1
                                                BEGIN
                                                    DELETE TOP (10000) ii
                                                    FROM InvoiceItems ii
                                                    INNER JOIN Invoices i
                                                        ON i.Id = ii.InvoiceId
                                                    WHERE i.MemberId = @MemberId
                                                      AND (
                                                            EXISTS (
                                                                SELECT 1
                                                                FROM ProductItems pi
                                                                WHERE pi.Id = ii.ProductItemId
                                                                  AND pi.StockId = @StockId
                                                            )
                                                         OR EXISTS (
                                                                SELECT 1
                                                                FROM mar.Archived_ProductItems api
                                                                WHERE api.Id = ii.ProductItemId
                                                                  AND api.StockId = @StockId
                                                            )
                                                      );

                                                    IF @@ROWCOUNT = 0 BREAK;
                                                END",
                                                new SqlParameter("@StockId", stock.Id),
                                                new SqlParameter("@MemberId", memberId));
            }
            progressValue += 3;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            using (var db = GetDataContext())
            {
                //using (var transaction = db.Database.BeginTransaction())
                //{

                // Remove InvoiceItems for ProductItems in the stock
                db.Database.CommandTimeout = 0;
                db.Database.ExecuteSqlCommand(
                      @"SELECT DISTINCT pi.Id
                        INTO #DeleteProductIds
                        FROM ProductItems pi
                        WHERE pi.StockId = @StockId
                        UNION
                        SELECT DISTINCT ai.Id
                        FROM mar.Archived_ProductItems ai
                        WHERE ai.StockId = @StockId;

                        WHILE 1 = 1 
                                                                BEGIN 
                                                                    DELETE TOP (10000) ii 
                                                                    FROM InvoiceItems ii 
                                                                    INNER JOIN Invoices i ON i.Id = ii.InvoiceId
                                                                    WHERE i.MemberId = @MemberId
                                                                          AND ii.ProductItemId IN (SELECT Id FROM #DeleteProductIds);

                                                                    IF @@ROWCOUNT = 0 
                                                                        BREAK;
                                                                END",
                new SqlParameter("@StockId", stock.Id),
                new SqlParameter("@MemberId", memberId));
                //transaction.Commit();
                //}
            }
            progressValue += 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            using (var db = GetDataContext())
            {
                //List<Guid> invoiceIdsToDelete = db.Database.SqlQuery<Guid>(@"SELECT i.Id
                //                                                            FROM Invoices i
                //                                                            WHERE i.MemberId = @MemberId 
                //                                                                AND NOT EXISTS (SELECT 1
                //                                                                                FROM InvoiceItems ii
                //                                                                                WHERE ii.InvoiceId = i.Id)",
                //                                new SqlParameter("@MemberId", memberId)).ToList();

                // Remove AccountsReceivable
                db.Database.CommandTimeout = 0;
                db.Database.ExecuteSqlCommand(@"DELETE ar
                                                FROM AccountsReceivable ar
                                                WHERE EXISTS (
                                                    SELECT 1
                                                    FROM Invoices i
                                                    WHERE i.Id = ar.InvoiceId
                                                      AND i.MemberId = @MemberId
                                                      AND NOT EXISTS (
                                                            SELECT 1
                                                            FROM InvoiceItems ii
                                                            WHERE ii.InvoiceId = i.Id
                                                      )
                                                );",
                                                new SqlParameter("@MemberId", memberId));
            }
            progressValue += 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            List<Guid> invoiceIdsToDelete = null;
            List<string> invoiceNumbersToDelete = null;
            //using (var db = GetDataContext())
            //{
            //    invoiceIdsToDelete = db.Invoices
            //                            .Where(i => i.MemberId == memberId)
            //                            .Where(i => !db.InvoiceItems.Any(ii => ii.InvoiceId == i.Id))
            //                            .Select(i => i.Id)
            //                            .ToList();

            //    invoiceNumbersToDelete = db.Invoices
            //                            .Where(i => i.MemberId == memberId)
            //                            .Where(i => !db.InvoiceItems.Any(ii => ii.InvoiceId == i.Id))
            //                            .Select(i => i.InvoiceNumber)
            //                            .ToList();
            //}

            // 221 - 611 Register in AccountingRecoords Accounting Receivable
            //using (var db = GetDataContext())
            //{
            //    db.Database.CommandTimeout = 0;
            //    db.Database.ExecuteSqlCommand(@"
            //                                    WHILE 1 = 1
            //                                    BEGIN
            //                                        DELETE TOP (5000) ar
            //                                    FROM AccountingRecords ar
            //                                    INNER JOIN Invoices i ON i.InvoiceNumber = ar.Description
            //                                    WHERE ar.MemberId = @MemberId
            //                                      AND ar.Debit = @DebitPlan
            //                                      AND ar.Credit = @CreditPlan
            //                                      AND i.MemberId = @MemberId
            //                                      AND NOT EXISTS (
            //                                            SELECT 1
            //                                            FROM InvoiceItems ii
            //                                            WHERE ii.InvoiceId = i.Id
            //                                      );
            //                                    IF @@ROWCOUNT = 0 BREAK;
            //                                    END",
            //    new SqlParameter("@MemberId", memberId),
            //    new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.AccountingReceivable),
            //    new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.Proceeds));
            //}
            //progressValue += 1;
            //ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            // 221 - 523 Register in AccountingRecoords Accounting Receivable
            //using (var db = GetDataContext())
            //{
            //    db.Database.CommandTimeout = 0;
            //    db.Database.ExecuteSqlCommand(@"
            //                                    WHILE 1 = 1
            //                                    BEGIN
            //                                        DELETE TOP (5000) ar
            //                                    FROM AccountingRecords ar
            //                                    INNER JOIN Invoices i ON i.InvoiceNumber = ar.Description
            //                                    WHERE ar.MemberId = @MemberId
            //                                      AND ar.Debit = @DebitPlan
            //                                      AND ar.Credit = @CreditPlan
            //                                      AND i.MemberId = @MemberId
            //                                      AND NOT EXISTS (
            //                                            SELECT 1
            //                                            FROM InvoiceItems ii
            //                                            WHERE ii.InvoiceId = i.Id
            //                                      );
            //                                    IF @@ROWCOUNT = 0 BREAK;
            //                                    END",
            //    new SqlParameter("@MemberId", memberId),
            //    new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.AccountingReceivable),
            //    new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.ReceivedInAdvance));
            //}
            //progressValue += 1;
            //ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            // 523 - 211 Register in AccountingRecoords Accounting Receivable
            //using (var db = GetDataContext())
            //{
            //    db.Database.CommandTimeout = 0;
            //    db.Database.ExecuteSqlCommand(@"
            //                                    WHILE 1 = 1
            //                                    BEGIN
            //                                        DELETE TOP (5000) ar
            //                                    FROM AccountingRecords ar
            //                                    INNER JOIN Invoices i ON i.InvoiceNumber = ar.Description
            //                                    WHERE ar.MemberId = @MemberId
            //                                      AND ar.Debit = @DebitPlan
            //                                      AND ar.Credit = @CreditPlan
            //                                      AND i.MemberId = @MemberId
            //                                      AND NOT EXISTS (
            //                                            SELECT 1
            //                                            FROM InvoiceItems ii
            //                                            WHERE ii.InvoiceId = i.Id
            //                                      );
            //                                    IF @@ROWCOUNT = 0 BREAK;
            //                                    END",
            //    new SqlParameter("@MemberId", memberId),
            //    new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.ReceivedInAdvance),
            //    new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.AccountingReceivable));
            //}
            //progressValue += 1;
            //ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            // 221 - 611 Register in AccountingRecoords Accounting Receivable
            // 221 - 523 Register in AccountingRecoords Accounting Receivable
            // 523 - 211 Register in AccountingRecoords Accounting Receivable
            using (var db = GetDataContext())
            {
                db.Database.CommandTimeout = 0;
                db.Database.ExecuteSqlCommand(@"
                                                WHILE 1 = 1
                                                BEGIN
                                                    DELETE TOP (10000) ar
                                                FROM AccountingRecords ar
                                                INNER JOIN Invoices i ON i.InvoiceNumber = ar.Description
                                                WHERE ar.MemberId = @MemberId
                                                  AND i.MemberId = @MemberId
                                                  AND NOT EXISTS (
                                                        SELECT 1
                                                        FROM InvoiceItems ii
                                                        WHERE ii.InvoiceId = i.Id
                                                  );
                                                IF @@ROWCOUNT = 0 BREAK;
                                                END",
                new SqlParameter("@MemberId", memberId));
            }
            progressValue += 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            // Finally remove Invoices without InvoiceItems
            using (var db = GetDataContext())
            {
                db.Database.CommandTimeout = 0;
                db.Database.ExecuteSqlCommand(@"DELETE i
                                                FROM Invoices i
                                                WHERE i.MemberId = @MemberId
                                                  AND NOT EXISTS (
                                                        SELECT 1
                                                        FROM InvoiceItems ii
                                                        WHERE ii.InvoiceId = i.Id
                                                  );",
                new SqlParameter("@MemberId", memberId));
            }
            progressValue += 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);
        }

        //Cash desks
        public async static void RemoveCashDesk(string progressKey)
        {
            ApplicationManager.SetProgress(progressKey, 0);
            MessageManager.OnMessage("Դրամարկղի հեռացման նախապատրաստում...");

            int memberId = ApplicationManager.MemberId;

            var cashDesks = SelectItemsManager.SelectCashDesks(CashDeskManager.GetAllCashDesks().Where(s => !s.IsActive).ToList(), true);
            if (cashDesks == null || cashDesks.Count == 0)
            {
                MessageManager.OnMessage(new MessageModel("Գործողության դադարեցում: Հեռացման ենթակա դրամարկղ առկա չէ: Հեռացման համար ընտրել պասիվ դրամարկղ:", MessageTypeEnum.Warning));
                ApplicationManager.RemoveProgress("progressKey");
                return;
            }

            try
            {
                bool taskResult = await Task.Run(() => RemoveCashDesksAsync(cashDesks, progressKey));

                if (taskResult)
                { MessageManager.OnMessage($"{DateTime.Now} Դրամարկղի հեռացումը կատարված է հաջողությամբ:"); }
                else
                { MessageManager.OnMessage($"{DateTime.Now} Դրամարկղի հեռացումը ձախողվել է:", MessageTypeEnum.Error); }
            }
            catch (Exception ex)
            {
                MessageManager.OnMessage($"{DateTime.Now} Դրամարկղի հեռացումը ձախողվել է: {ex.ToString()}", MessageTypeEnum.Error);
            }
            finally
            {
                ApplicationManager.Instance.SetProgressValue(progressKey, 100);
            }
        }

        private async static Task<bool> RemoveCashDesksAsync(List<CashDesk> cashDesks, string progressKey)
        {
            int memberId = ApplicationManager.MemberId;
            int progressValue = 1;
            ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

            try
            {
                for (var i = 0; i < cashDesks.Count; i++)
                {
                    CashDesk cashdesk = cashDesks[i];
                    MessageManager.OnMessage($"{DateTime.Now} Հեռացվում է դրամարկղը: {cashdesk.Name}");
                    ApplicationManager.SetProgress(progressKey, progressValue);

                    using (var db = GetDataContext())
                    {
                        // !521 - 251 Register in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            //string idList = string.Join(",", accountingRecordIds.Select(id => $"'{id}'"));
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND Credit=@CreditPlan
                                                                AND CreditGuidId = @CashDeskId",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.PurchasePayables),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.CashDesk),
                                        new SqlParameter("@CashDeskId", cashdesk.Id));

                            transaction.Commit();
                        }
                        progressValue += 1;
                        ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                        // !521 - 224 Register in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            //string idList = string.Join(",", accountingRecordIds.Select(id => $"'{id}'"));
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND Credit=@CreditPlan
                                                                AND CreditGuidId = @CashDeskId",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.Prepayments),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.CashDesk),
                                        new SqlParameter("@CashDeskId", cashdesk.Id));

                            transaction.Commit();
                        }
                        progressValue += 1;
                        ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                        // 251 - 221 Register in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            //string idList = string.Join(",", accountingRecordIds.Select(id => $"'{id}'"));
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND Credit=@CreditPlan
                                                                AND DebitGuidId = @CashDeskId",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.CashDesk),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.AccountingReceivable),
                                        new SqlParameter("@CashDeskId", cashdesk.Id));

                            transaction.Commit();
                        }
                        progressValue += 1;
                        ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                        // 251 - 523 Register in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            //string idList = string.Join(",", accountingRecordIds.Select(id => $"'{id}'"));
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND Credit=@CreditPlan
                                                                AND DebitGuidId = @CashDeskId",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.CashDesk),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.ReceivedInAdvance),
                                        new SqlParameter("@CashDeskId", cashdesk.Id));

                            transaction.Commit();
                        }
                        progressValue += 1;
                        ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                        // 224 - 251 Register in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            //string idList = string.Join(",", accountingRecordIds.Select(id => $"'{id}'"));
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND Credit=@CreditPlan
                                                                AND CreditGuidId = @CashDeskId",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.Prepayments),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.CashDesk),
                                        new SqlParameter("@CashDeskId", cashdesk.Id));

                            transaction.Commit();
                        }
                        progressValue += 1;
                        ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                        // 251 - 251 Register in AccountingRecoords
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            //string idList = string.Join(",", accountingRecordIds.Select(id => $"'{id}'"));
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM AccountingRecords
                                                                WHERE MemberId = @MemberId
                                                                AND Debit = @DebitPlan 
                                                                AND Credit=@CreditPlan
                                                                AND (DebitGuidId = @CashDeskId OR CreditGuidId=@CashDeskId)",
                                        new SqlParameter("@MemberId", memberId),
                                        new SqlParameter("@DebitPlan", (int)AccountingPlanEnum.CashDesk),
                                        new SqlParameter("@CreditPlan", (int)AccountingPlanEnum.CashDesk),
                                        new SqlParameter("@CashDeskId", cashdesk.Id));

                            transaction.Commit();
                        }
                        progressValue += 1;
                        ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                        // SaleInCash
                        using (var transaction = db.Database.BeginTransaction())
                        {
                            db.Database.CommandTimeout = 300;
                            db.Database.ExecuteSqlCommand(@"DELETE FROM SaleInCash
                                                                WHERE CashDeskId = @CashDeskId",
                                        new SqlParameter("@CashDeskId", cashdesk.Id));

                            transaction.Commit();
                        }
                    }
                    progressValue += 1;
                    ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);

                    // Remove cashdesk
                    using (var db = GetDataContext())
                    {
                        var exCashdesk = db.CashDesk.SingleOrDefault(s => s.Id == cashdesk.Id);
                        if (exCashdesk != null)
                        {
                            db.CashDesk.Remove(exCashdesk);
                            db.SaveChanges();
                        }
                    }

                    progressValue = 100 * (i + 1) / cashDesks.Count;
                    ApplicationManager.Instance.SetProgressValue(progressKey, progressValue);
                }
                return true;
            }
            catch (Exception ex)
            {
                MessageManager.OnMessage($"Դրամարկղի հեռացումը ձախողվել է: {ex.ToString()}", MessageTypeEnum.Error);
                return false;
            }
        }
        #endregion

    }
}
