namespace AccountingTools.Enums
{
    public enum AccountingPlanEnum
    {
        None = 0,
        AllPlans = 1,
        //1 Ոչ ընթացիկ ակտիվներ

        //2 Ընթացիկ ակտիվներ
        /// <summary>
        /// 216 Ապրանքներ
        /// </summary>
        Purchase = 216,
        /// <summary>
        /// 221 Դեբիտորական պարտքեր վաճառքի գծով
        /// </summary>
        AccountingReceivable = 221,
        /// <summary>
        /// 224 Տրված ընթացիկ կանխավճարներ
        /// </summary>
        Prepayments = 224,
        /// <summary>
        /// 251 Դրամարկղ
        /// </summary>
        CashDesk = 251,
        /// <summary>
        /// 252 Հաշվարկային հաշիվ
        /// </summary>
        Accounts = 252,
        //3 Սեփական կապիտալ
        /// <summary>
        /// 311 Կանոնադրական կապիտալ
        /// </summary>
        EquityBase = 311,

        //4 Ոչ ընթացիկ պարտավորություններ

        //5 Ընթացիկ պարտավորություններ
        /// <summary>
        /// 521 Կրեդիտորական պերտքեր գնումների գծով
        /// </summary>
        PurchasePayables = 521,

        /// <summary>
        /// 523 Ստացված կանխավճարներ
        /// </summary>
        ReceivedInAdvance = 523,
        /// <summary>
        /// Represents a debit transaction type used for processing salary payments.
        /// </summary>
        DebitForSalary = 527,

        //6 Եկամուտներ
        /// <summary>
        /// 611 Հասույթ
        /// </summary>
        Proceeds = 611,

        //7 Ծախսեր
        /// <summary>
        /// 711 Իրացված արտադրանքի, ապրանքների, աշխատանքների, ծառայությունների ինքնարժեք
        /// </summary>
        CostPrice = 711,
        /// <summary>
        /// 712 Իրացման ծախսեր
        /// </summary>
        SalesCosts = 712,
        /// <summary>
        /// 714 Այլ գործառնական ծախսեր
        /// </summary>
        OtherOperationalExpenses = 714,

        //8 Կառավարչական հաշվառման հաշիվներ
        //9 Արտահաշվեկշռային հաշիվներ

        /// <summary>
        /// Այլ
        /// </summary>
        BalanceDebetCredit = 221521,
    }
}