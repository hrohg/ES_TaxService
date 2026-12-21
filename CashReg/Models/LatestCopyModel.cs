using CashReg.Interfaces;

namespace CashReg.Models
{
    /// <summary>
    /// Վերջին կտրոնի կրկնօրինակի տպման հարցումը (գործողության կոդ 5)
    /// </summary>
    public class RequestPrintReceiptLatestCopy: IReceiptLatestCopy
    {
        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get; private set; }

        /// <summary>
        /// Ստեղծում է կրկնօրինակի տպման հարցումը
        /// </summary>
        /// <param name="seqValue">Հարցման հերթական համարը</param>
        public RequestPrintReceiptLatestCopy(int seqValue)
        {
            seq = seqValue;
        }
    }
}
