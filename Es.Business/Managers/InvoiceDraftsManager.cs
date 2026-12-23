using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using ES.Common.Enumerations;
using ES.Common.Helpers;
using ES.Common.Managers;
using ES.Data.Helper;

namespace ES.Business.Managers
{
    /// <summary>
    /// Draft: a local copy of an invoice that is not saved yet
    /// </summary>
    public class InvoiceDraft
    {
        /// <summary>Id of the draft, not of the invoice: the same invoice can have several drafts</summary>
        public Guid Id { get; set; }
        /// <summary>null: the file can not be read</summary>
        public SerializableInvoice Content { get; set; }
        public DateTime ModifiedDate { get; set; }
        /// <summary>Is open in this or in another copy of the program</summary>
        public bool IsOpen { get; set; }
    }

    /// <summary>
    /// Local files of the invoices that are not saved yet. A draft is kept until the invoice is saved or the user deletes it.
    /// </summary>
    public static class InvoiceDraftsManager
    {
        private static readonly Regex FileNameRegex = new Regex(@"^_\$(?<id>[0-9a-f-]{36})\.xml$", RegexOptions.IgnoreCase);

        #region External methods
        /// <summary>A junior seller can not give up an invoice that is not saved, so he can not delete its draft either</summary>
        public static bool CanDiscard
        {
            get { return ApplicationManager.IsInRole(UserRoleEnum.Seller) || !ApplicationManager.IsInRole(UserRoleEnum.JuniorSeller); }
        }

        /// <summary>
        /// Marks the draft as open. Windows releases the mark when the program is closed in any way.
        /// </summary>
        /// <returns>Dispose it when the draft is closed. null: it is already open.</returns>
        public static IDisposable TryLock(Guid id)
        {
            try
            {
                bool isNew;
                var mark = new Mutex(false, GetLockName(id), out isNew);
                if (isNew) return mark;
                mark.Dispose();
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static bool Save(Guid id, SerializableInvoice invoice)
        {
            if (invoice == null) return false;
            try
            {
                var path = PathHelper.GetMemberDraftFilePath(id, ApplicationManager.Member.Id);
                if (string.IsNullOrEmpty(path)) return false;
                StorageManager.Write(path, s =>
                {
                    if (!XmlManager.Save(invoice, s)) throw new IOException("The draft can not be written.");
                });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <returns>All drafts of the active member, the last changed first</returns>
        public static List<InvoiceDraft> GetDrafts()
        {
            var drafts = new List<InvoiceDraft>();
            var folder = PathHelper.GetMemberDraftsPath(ApplicationManager.Member.Id);
            if (string.IsNullOrEmpty(folder)) return drafts;
            foreach (var path in Directory.GetFiles(folder))
            {
                Guid id;
                var match = FileNameRegex.Match(Path.GetFileName(path));
                if (!match.Success || !Guid.TryParse(match.Groups["id"].Value, out id)) continue;
                var content = XmlManager.Load<SerializableInvoice>(path);
                // Saved or deleted meanwhile by another copy of the program
                if (content == null && !File.Exists(path)) continue;
                drafts.Add(new InvoiceDraft
                {
                    Id = id,
                    Content = content != null && content.Invoice != null && content.InvoiceItems != null ? content : null,
                    ModifiedDate = File.GetLastWriteTime(path),
                    IsOpen = IsOpen(id)
                });
            }
            return drafts.OrderByDescending(s => s.ModifiedDate).ToList();
        }

        public static bool Remove(Guid id)
        {
            try
            {
                var path = PathHelper.GetMemberDraftFilePath(id, ApplicationManager.Member.Id);
                if (string.IsNullOrEmpty(path)) return false;
                File.Delete(path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        #endregion External methods

        #region Internal methods
        private static string GetLockName(Guid id)
        {
            // Global: the same Windows user can work in several sessions
            return string.Format(@"Global\ESS.EsMarket.Draft.{0:N}", id);
        }

        private static bool IsOpen(Guid id)
        {
            Mutex mark;
            try
            {
                if (!Mutex.TryOpenExisting(GetLockName(id), out mark)) return false;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
            mark.Dispose();
            return true;
        }
        #endregion Internal methods
    }
}
