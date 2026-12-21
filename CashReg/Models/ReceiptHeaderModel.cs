using System.Collections.Generic;
using CashReg.Helper;

namespace CashReg.Models
{
    /// <summary>
    /// Կտրոնի վերնագրի և վերջնագրի տողերի կարգավորման հարցումը (գործողության կոդ 7)
    /// </summary>
    public class RequestReceiptHeader
    {
        private readonly int _seq;
        private readonly List<ReceiptHeader> _headers = new List<ReceiptHeader>();
        private readonly List<ReceiptHeader> _footers = new List<ReceiptHeader>();
        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get { return _seq; } }
        /// <summary>
        /// Կտրոնի վերնագրի տողերը
        /// </summary>
        public List<ReceiptHeader> headers { get { return _headers; } }
        /// <summary>
        /// Կտրոնի վերջնագրի տողերը
        /// </summary>
        public List<ReceiptHeader> footers { get { return _footers; } }
        /// <summary>
        /// Ավելացնում է վերնագրի տող
        /// </summary>
        /// <param name="item">Տողը</param>
        public void AddHeader(ReceiptHeader item)
        { _headers.Add(item); }
        /// <summary>
        /// Ավելացնում է վերջնագրի տող
        /// </summary>
        /// <param name="item">Տողը</param>
        public void AddFooter(ReceiptHeader item)
        { _footers.Add(item); }
        /// <summary>
        /// Ստեղծում է դատարկ հարցումը
        /// </summary>
        /// <param name="value">Հարցման հերթական համարը</param>
        public RequestReceiptHeader(int value)
        {
            _seq = value;
        }
    }
}
