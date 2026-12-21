namespace CashReg.Models
{
    /// <summary>
    /// 4.5.8 Կանխիկի մուտք, կանխիկի ելք
    /// </summary>
    public class CashModel
    {
        #region Internal properties
        #endregion

        #region External properties
        /// <summary>
        /// Հարցման հերթական համար
        /// </summary>
        public long seq { get; set; }

        /// <summary>
        /// Գումարի չափ
        /// </summary>
        public double amount { get; set; }

        /// <summary>
        /// True-ի դեպքում կանխիկի մուտք է False-ի դեպքում կանխիկի ելք
        /// </summary>
        public bool isCashIn { get; set; }

        /// <summary>
        /// Գանձապահի համար
        /// </summary>
        public int cashierId { get; set; }

        /// <summary>
        /// Մեկնաբանություն
        /// </summary>
        public string description { get; set; }
        #endregion

        #region Constructors
        /// <summary>
        /// Ստեղծում է կանխիկի մուտքի կամ ելքի հարցումը
        /// </summary>
        /// <param name="seqValue">Հարցման հերթական համարը</param>
        /// <param name="amountValue">Գումարի չափը</param>
        /// <param name="isCashInValue">true՝ կանխիկի մուտք, false՝ կանխիկի ելք</param>
        /// <param name="cashierId">Գանձապահի համարը</param>
        /// <param name="desc">Մեկնաբանություն</param>
        public CashModel(long seqValue, double amountValue, bool isCashInValue, int cashierId, string desc)
        {
            seq = seqValue;
            amount = amountValue;
            isCashIn = isCashInValue;
            this.cashierId = cashierId;
            description = desc;
        }
        #endregion
    }
}
