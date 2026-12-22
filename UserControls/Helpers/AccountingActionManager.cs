using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using AccountingTools.Enums;
using ES.Business.Managers;
using ES.Business.Models;
using ES.Common.Managers;
using ES.DataAccess.Models;
using UserControls.ControlPanel.Controls;
using UserControls.ViewModels;

namespace UserControls.Helpers
{
    public class AccountingActionManager
    {
        /// <summary>
        /// Asks how the partner pays and selects the cash desk (cash) or the bank account (non-cash).
        /// ECR is active: a partner with TIN can pay only non-cash, so the cash question is skipped.
        /// </summary>
        /// <param name="partnerTin">Partner TIN or null</param>
        /// <param name="useExtPos">false: ECR takes the payment by card; true: the money is already received, ECR only prints the receipt</param>
        /// <returns>null: canceled or no cash desk (the user is already notified)</returns>
        private static CashDesk SelectPaymentCashDesk(string partnerTin, out bool useExtPos)
        {
            useExtPos = true;
            bool? isCash = null;
            if (ApplicationManager.Settings.IsEcrActivated)
            {
                isCash = false;
                if (string.IsNullOrWhiteSpace(partnerTin))
                {
                    var cashAnswer = MessageManager.ShowMessage("Վճարումն ընդունե՞լ կանխիկ:\n\n" +
                        "Yes - կանխիկ վճարում\n" +
                        "No - անկանխիկ վճարում\n" +
                        "Cancel - դադարեցնել գործողությունը", "Վճարման եղանակ", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (cashAnswer != MessageBoxResult.Yes && cashAnswer != MessageBoxResult.No) return null;
                    isCash = cashAnswer == MessageBoxResult.Yes;
                }
                if (isCash == false && !ApplicationManager.Settings.SettingsContainer.MemberSettings.EcrConfig.UseExtPos)
                {
                    var cardAnswer = MessageManager.ShowMessage("Վճարումը կատարե՞լ քարտով՝ ՀԴՄ-ի միջոցով:\n\n" +
                        "Yes - ՀԴՄ-ն կպահանջի քարտը\n" +
                        "No - վճարումն արդեն կատարված է, կտպվի միայն կտրոնը\n" +
                        "Cancel - դադարեցնել գործողությունը", "Անկանխիկ վճարում", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (cardAnswer != MessageBoxResult.Yes && cardAnswer != MessageBoxResult.No) return null;
                    useExtPos = cardAnswer == MessageBoxResult.No;
                }
            }

            var cashDesk = SelectItemsManager.SelectDefaultSaleCashDesks(isCash, false, isCash == false ? "Ընտրել բանկային հաշիվ" : "Ընտրել դրամարկղ").FirstOrDefault();
            if (cashDesk == null)
            {
                MessageManager.ShowMessage(isCash == false ? "Բանկային հաշիվ ընտրված կամ հայտնաբերված չէ։" : "Դրամարկղ ընտրված կամ հայտնաբերված չէ։", "Թերի տվյալներ");
            }
            return cashDesk;
        }

        //221
        private static void RepaymentOfReceivable()
        {
            var accountingRecords = new AccountingRecordsModel(DateTime.Now, ApplicationManager.Member.Id, ApplicationManager.GetEsUser.UserId);
            accountingRecords.Debit = (int)AccountingPlanEnum.CashDesk;
            accountingRecords.Credit = (int)AccountingPlanEnum.AccountingReceivable;
            var partner = SelectItemsManager.SelectPartner();
            if (partner == null)
            {
                MessageManager.ShowMessage("Գործընկեր ընտրված չէ։", "Թերի տվյալներ");
                return;
            }
            bool useExtPos;
            var cashDesk = SelectPaymentCashDesk(partner.TIN, out useExtPos);
            if (cashDesk == null) return;
            accountingRecords.DebitGuidId = cashDesk.Id;
            accountingRecords.CreditGuidId = partner.Id;
            var ctrlAccountingRecords =
                new CtrlAccountingRecords(new AccountingRecordsViewModel(accountingRecords,
                    "Դեբիտորական պարտքի մարում \n Գործընկեր։ " + partner.FullName + "\n" +
                    "Դեբտորական պարտք։ " + partner.Debit + "\n" +
                    "Կերդիտորական պարտք։ " + partner.Credit));
            ctrlAccountingRecords.ShowDialog();
            var repaymentAccountingRecord = ctrlAccountingRecords.AccountingRecord;
            if (!ctrlAccountingRecords.Result || repaymentAccountingRecord == null ||
                repaymentAccountingRecord.Amount == 0) return;
            repaymentAccountingRecord.DebitGuidId = cashDesk.Id;
            repaymentAccountingRecord.CreditGuidId = partner.Id;
            var depositAccountingRecords = new AccountingRecordsModel(date: repaymentAccountingRecord.RegisterDate,
                memberId: repaymentAccountingRecord.MemberId, registeredId: repaymentAccountingRecord.RegisteredId)
            {
                Amount = 0,
                Description = repaymentAccountingRecord.Description,
                Debit = (int)AccountingPlanEnum.CashDesk,
                Credit = (int)AccountingPlanEnum.ReceivedInAdvance,
                DebitGuidId = repaymentAccountingRecord.DebitGuidId,
                CreditGuidId = repaymentAccountingRecord.CreditGuidId,
            };

            if (repaymentAccountingRecord.Amount > partner.Debit)
            {
                if (MessageBox.Show(
                    "Վճարվել է " + (repaymentAccountingRecord.Amount - partner.Debit) + " դրամ ավել։ \n" +
                    "Ավելացնել " + (repaymentAccountingRecord.Amount - partner.Debit) + " դրամ որպես կանխավճար։",
                    "Գերավճար", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                {
                    return;
                }
                depositAccountingRecords.Amount = repaymentAccountingRecord.Amount - partner.Debit;
            }
            repaymentAccountingRecord.Amount -= depositAccountingRecords.Amount;
            if (!AccountingRecordsManager.SetPartnerPayment(depositeAccountRecords: depositAccountingRecords, repaymentAccountingRecords: repaymentAccountingRecord))
            {
                MessageManager.ShowMessage("Վճարումն ընդհատվել է։ Խնդրում ենք փորձել ևս մեկ անգամ։", "Վճարում");
                return;
            }

            CashManager.Instance.UpdatePartnersAsync();

            // TODO: Transaction issue (DB <-> ECR).
            // Repayment and prepayment are saved to DB atomically (SetPartnerPayment uses TransactionScope),
            // but the ECR prepayment receipt is printed only after the DB commit and is not part of that transaction.
            // If ECR fails, DB keeps the payment while ECR has no receipt, so cash desk and ECR totals diverge.
            // Needed: one consistent operation (e.g. ECR first and DB only on success, or a pending/retry
            // state for unregistered ECR operations).
            if (ApplicationManager.Settings.IsEcrActivated)
            {
                // The whole payment (debt and overpaid part) is one prepayment receipt:
                // the sale receipt already registered the debt as used prepayment (SaleInvoiceViewModel.BuildEcrPaid).
                EcrManager.PrintPrepayment(repaymentAccountingRecord.Amount + depositAccountingRecords.Amount, cashDesk.IsCash, partner.TIN, useExtPos);
            }

            MessageManager.ShowMessage("Վճարումն իրականացվել է հաջողությամբ։", "Վճարում");
        }
        //521
        private static void RepaymentOfDebts()
        {
            var accountingRecords = new AccountingRecordsModel(DateTime.Now, ApplicationManager.Instance.GetMember.Id, ApplicationManager.GetEsUser.UserId);
            accountingRecords.Debit = (int)AccountingPlanEnum.PurchasePayables;
            accountingRecords.Credit = (int)AccountingPlanEnum.CashDesk;
            var partner = SelectItemsManager.SelectPartners(false, "Ընտրել գործընկեր").FirstOrDefault();
            var fromCashDesk = SelectItemsManager.SelectDefaultSaleCashDesks(null, false, "Ընտրել ելքագրվող դրամարկղը").FirstOrDefault();
            if (partner == null || fromCashDesk == null)
            {
                MessageManager.ShowMessage("Թերի տվյալներ", "Վճարում");
                return;
            }
            accountingRecords.DebitGuidId = partner.Id;
            accountingRecords.CreditGuidId = fromCashDesk.Id;

            var description = "Գործընկեր։ " + partner.FullName + "։ Կրեդիտորական պարտք։" + partner.Credit + " դր․" + "\n" +
                "Ելքագրվող դրամարկդ։ " + fromCashDesk.Name + " առկա է։ " + fromCashDesk.Total + " դր․";
            var ui = new CtrlAccountingRecords(new AccountingRecordsViewModel(accountingRecords, description));
            ui.ShowDialog();

            var accountingRecord = ui.AccountingRecord;
            if (!ui.Result || accountingRecord == null ||
                accountingRecords.Amount == 0) return;
            if (accountingRecords.Amount > fromCashDesk.Total)
            {
                MessageManager.ShowMessage("Գործողությունն ընդհատված է։ Վճարվել է ավելի շատ քան առկա է։", "Գործողության ընդհատում");
                return;
            }
            if (accountingRecords.Amount > partner.Credit)
            {
                MessageManager.ShowMessage("Գործողությունն ընդհատված է։ Վճարվել է ավելի շատ քան կրեդիտորական պարտքն է։", "Վճարում");
                return;
            }
            if (AccountingRecordsManager.SetRepaymentOfDebts(accountingRecords, ApplicationManager.Instance.GetMember.Id))
            {
                CashManager.Instance.UpdatePartnersAsync();
                MessageManager.ShowMessage("Վճարումն իրականացվել է հաջողությամբ։", "Վճարում");
                // TODO: Transaction issue (DB <-> ECR), see RepaymentOfReceivable.
                if (ApplicationManager.Settings.IsEcrActivated)
                {
                    EcrManager.RepaymentOfDebts((double)accountingRecords.Amount, partner.FullName);
                }
            }
            else
            {
                MessageManager.ShowMessage("Վճարումն ընդհատվել է։ Խնդրում ենք փորձել ևս մեկ անգամ։", "Վճարում");
            }
        }
        //523
        private static void ReceivedInAdvance()
        {
            var accountingRecords = new AccountingRecordsModel(DateTime.Now, ApplicationManager.Instance.GetMember.Id, ApplicationManager.GetEsUser.UserId);
            accountingRecords.Debit = (int)AccountingPlanEnum.CashDesk;
            accountingRecords.Credit = (int)AccountingPlanEnum.ReceivedInAdvance;
            var partner = SelectItemsManager.SelectPartner();
            if (partner == null)
            {
                MessageManager.ShowMessage("Գործընկեր ընտրված չէ։", "Թերի տվյալներ");
                return;
            }
            bool useExtPos;
            var cashDesk = SelectPaymentCashDesk(partner.TIN, out useExtPos);
            if (cashDesk == null) return;
            accountingRecords.DebitGuidId = cashDesk.Id;
            accountingRecords.CreditGuidId = partner.Id;
            var ctrlAccountingRecords = new CtrlAccountingRecords(new AccountingRecordsViewModel(accountingRecords,
                "Կանխավճար \n" +
                "Գործընկեր։ " + partner.FullName + "\n" +
                 "Դեբիտորական պարտք։ " + (partner.Debit != null ? partner.Debit.ToString() : "0") + "\n" +
                    "Կրեդիտորական պարտք։ " + (partner.Credit != null ? partner.Credit.ToString() : "0")));
            ctrlAccountingRecords.ShowDialog();
            var receivedInAdvance = ctrlAccountingRecords.AccountingRecord;
            if (!ctrlAccountingRecords.Result || receivedInAdvance == null || receivedInAdvance.Amount == 0) return;
            receivedInAdvance.CreditGuidId = partner.Id;
            receivedInAdvance.DebitGuidId = cashDesk.Id;
            if (AccountingRecordsManager.SetPartnerPayment(depositeAccountRecords: receivedInAdvance, repaymentAccountingRecords: null))
            {
                CashManager.Instance.UpdatePartnersAsync();
                // TODO: Transaction issue (DB <-> ECR), see RepaymentOfReceivable.
                if (ApplicationManager.Settings.IsEcrActivated)
                {
                    EcrManager.PrintPrepayment(receivedInAdvance.Amount, cashDesk.IsCash, partner.TIN, useExtPos);
                }
                MessageManager.ShowMessage("Վճարումն իրականացվել է հաջողությամբ։", "Վճարում");
            }
            else
            {
                MessageManager.ShowMessage("Վճարումն ընդհատվել է։ Խնդրում ենք փորձել ևս մեկ անգամ։", "Վճարում");
            }
        }

        private static void OnPrepayments()
        {
            var accountingRecords = new AccountingRecordsModel(DateTime.Now, ApplicationManager.Instance.GetMember.Id, ApplicationManager.GetEsUser.UserId);
            accountingRecords.Debit = (int)AccountingPlanEnum.Prepayments;
            accountingRecords.Credit = (int)AccountingPlanEnum.CashDesk;

            var partner = SelectItemsManager.SelectPartner();
            if (partner == null)
            {
                MessageManager.ShowMessage("Գործընկեր ընտրված չէ։", "Թերի տվյալներ");
                return;
            }
            accountingRecords.DebitGuidId = partner.Id;

            var cashDesk = SelectItemsManager.SelectDefaultSaleCashDesks(null, false, "Ընտրել դրամարկղ").FirstOrDefault();
            if (cashDesk == null)
            {
                MessageManager.ShowMessage("Դրամարկղ հայտնաբերված չէ։", "Թերի տվյալներ");
                return;
            }
            accountingRecords.CreditGuidId = cashDesk.Id;

            var ctrlAccountingRecords = new CtrlAccountingRecords(new AccountingRecordsViewModel(accountingRecords,
                "Տրված կանխավճար \n" +
                "Գործընկեր։ " + partner.FullName + "\n" +
                 "Դեբիտորական պարտք։ " + (partner.Debit.ToString(CultureInfo.InvariantCulture)) + "\n" +
                    "Կրեդիտորական պարտք։ " + (partner.Credit.ToString(CultureInfo.InvariantCulture))));
            ctrlAccountingRecords.ShowDialog();
            var accountingRecord = ctrlAccountingRecords.AccountingRecord;
            accountingRecord.DebitGuidId = partner.Id;
            accountingRecord.CreditGuidId = cashDesk.Id;
            if (!ctrlAccountingRecords.Result || accountingRecord.Amount == 0) return;
            if (cashDesk.Total < accountingRecord.Amount)
            {
                MessageManager.ShowMessage("Անբավարար միջոցներ:", "Անբավարար միջոցներ");
                return;
            }

            if (AccountingRecordsManager.SetPartnerPrepayment(accountingRecord))
            {
                ApplicationManager.CashManager.UpdatePartnersAsync();
            }
            else
            {
                MessageManager.ShowMessage("Վճարումն ընդհատվել է։ Խնդրում ենք փորձել ևս մեկ անգամ։", "Վճարում");
            }

        }

        //
        private static void BalnceDebetCredit()
        {
            var partner = SelectItemsManager.SelectPartner(PartnersManager.GetPartners().Where(s => s.Credit != 0 && s.Debit != 0));
            if (partner == null) return;
            //if (partner.Credit == 0 || partner.Debit == 0)
            //{
            //    MessageBox.Show(string.Format("Պատվիրատու: {0}\nԿանխավճար: {1}\nՊարտք: {2}\n Գործողությունը հնարավոր չէ շարունակել:", partner.FullName, partner.Credit, partner.Debit), "Դեբիտորական և կրեդիտորական պարտքերի մարում", MessageBoxButton.OK, MessageBoxImage.Warning);
            //    return;
            //}

            var accountingRecords = new AccountingRecordsModel(DateTime.Now, ApplicationManager.Instance.GetMember.Id, ApplicationManager.GetEsUser.UserId);
            accountingRecords.Debit = (int)AccountingPlanEnum.PurchasePayables;
            accountingRecords.Credit = (int)AccountingPlanEnum.AccountingReceivable;

            accountingRecords.CreditGuidId = partner.Id;
            accountingRecords.DebitGuidId = partner.Id;
            accountingRecords.Amount = Math.Min(partner.Credit, partner.Debit);

            if (AccountingRecordsManager.BalanceDebetCredit(accountingRecords))
            {
                CashManager.Instance.UpdatePartnersAsync();
                MessageBox.Show(string.Format("Պատվիրատու: {0}\nԿանխավճար: {1}\nՊարտք: {2}\n Վճարումն իրականացվել է հաջողությամբ։", partner.FullName, partner.Credit, partner.Debit), "Դեբիտորական և կրեդիտորական պարտքերի մարում", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageManager.ShowMessage("Վճարումն ընդհատվել է։ Խնդրում ենք փորձել ևս մեկ անգամ։", "Վճարում");
            }
        }

        public static void Action(AccountingPlanEnum accountingPlan)
        {
            switch (accountingPlan)
            {
                case AccountingPlanEnum.AllPlans:
                    var ctrlAccountingRecords = new CtrlAccountingRecords();
                    ctrlAccountingRecords.ShowDialog();
                    break;
                case AccountingPlanEnum.None:
                    break;
                case AccountingPlanEnum.Purchase:
                    break;
                case AccountingPlanEnum.AccountingReceivable:
                    RepaymentOfReceivable();
                    break;
                case AccountingPlanEnum.Prepayments:
                    OnPrepayments();
                    break;
                case AccountingPlanEnum.CashDesk:
                    break;
                case AccountingPlanEnum.Accounts:
                    break;
                case AccountingPlanEnum.EquityBase:
                    break;
                case AccountingPlanEnum.PurchasePayables:
                    RepaymentOfDebts();
                    break;
                case AccountingPlanEnum.ReceivedInAdvance:
                    ReceivedInAdvance();
                    break;
                case AccountingPlanEnum.DebitForSalary:
                    break;
                case AccountingPlanEnum.Proceeds:
                    break;
                case AccountingPlanEnum.CostPrice:
                    break;
                case AccountingPlanEnum.SalesCosts:
                    break;
                case AccountingPlanEnum.OtherOperationalExpenses:
                    break;
                //Other
                case AccountingPlanEnum.BalanceDebetCredit:
                    BalnceDebetCredit();
                    break;
                default:
                    throw new ArgumentOutOfRangeException("accountingPlan", accountingPlan, null);
            }
        }
    }
}
