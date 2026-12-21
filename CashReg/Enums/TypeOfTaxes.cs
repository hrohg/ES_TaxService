using System.ComponentModel;

namespace CashReg.Enums
{
    /// <summary>
    /// Հարկման տեսակը (ՀԴՄ բաժնի տեսակ)
    /// </summary>
    public enum TypeOfTaxes
    {
        /// <summary>
        /// Անհայտ հարկման տեսակ
        /// </summary>
        [Description("Անհայտ հարկման տեսակ")]
        None = 0,
        /// <summary>
        /// ԱԱՀ-ով հարկվող
        /// </summary>
        [Description("ԱԱՀ ով հարկվող")]
        WithVat = 1,
        /// <summary>
        /// ԱԱՀ-ով չհարկվող
        /// </summary>
        [Description("ԱԱՀ ով չհարկվող")]
        WithoutVat = 2,
        /// <summary>
        /// Շրջանառության հարկ
        /// </summary>
        [Description("Շրջանառության հարկ")]
        TurnoverTax = 3,
        /// <summary>
        /// Արտոնագրային վճար (այժմ չի կիրառվում)
        /// </summary>
        [Description("Արտոնագրային վճար")]
        PatentFee = 4, // Այժմ չեն կիրառվում
        /// <summary>
        /// Հաստատագրված վճար (այժմ չի կիրառվում)
        /// </summary>
        [Description("Հաստատագրված վճար")]
        FixedFee = 5, // Այժմ չեն կիրառվում
        /// <summary>
        /// Ընտանեկան ձեռնարկատիրություն (այժմ չի կիրառվում)
        /// </summary>
        [Description("Ընտանեկան ձեռնարկատիրություն")]
        FamilyBusiness = 6, // Այժմ չեն կիրառվում
        /// <summary>
        /// Միկրո ձեռնարկատիրություն
        /// </summary>
        [Description("Միկրո ձեռնարկատիրություն")]
        MicroBusiness = 7
    }
}
