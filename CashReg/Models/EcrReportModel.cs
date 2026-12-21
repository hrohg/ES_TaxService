using CashReg.Helper;

namespace CashReg.Models
{
    /// <summary>
    /// Հաշվետվության տպման հարցումը (գործողության կոդ 9)
    /// </summary>
    public class EcrReportRequestModel
    {
        #region External properties
        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get; set; }
        /// <summary>
        /// Հաշվետվության տեսակը (ReportType)
        /// </summary>
        public int reportType { get; set; }
        /// <summary>
        /// Բաժնի համարը՝ հաշվետվությունը ըստ բաժնի ֆիլտրելու համար, null՝ բոլորը
        /// </summary>
        public int? deptId { get; set; }
        /// <summary>
        /// Գանձապահի համարը՝ հաշվետվությունը ըստ գանձապահի ֆիլտրելու համար, null՝ բոլորը
        /// </summary>
        public int? cashierId { get; set; }
        /// <summary>
        /// Գործարքի տեսակը՝ հաշվետվությունը ըստ տեսակի ֆիլտրելու համար, null՝ բոլորը
        /// </summary>
        public int? transactionTypeId { get; set; }
        /// <summary>
        /// Ժամանակահատվածի սկիզբը (Unix ժամանակ)
        /// </summary>
        public long startDate { get; set; }
        /// <summary>
        /// Ժամանակահատվածի վերջը (Unix ժամանակ)
        /// </summary>
        public long endDate { get; set; }
        #endregion
        /// <summary>
        /// Ստեղծում է հաշվետվության հարցումը առանց ֆիլտրերի
        /// </summary>
        /// <param name="seqValue">Հարցման հերթական համարը</param>
        /// <param name="type">Հաշվետվության տեսակը</param>
        /// <param name="startDateValue">Ժամանակահատվածի սկիզբը</param>
        /// <param name="endDateValue">Ժամանակահատվածի վերջը</param>
        public EcrReportRequestModel(int seqValue, ReportType type, long startDateValue, long endDateValue)
        {
            seq = seqValue;
            reportType = (int) type;
            startDate = startDateValue;
            endDate = endDateValue;
        }

    }
}
