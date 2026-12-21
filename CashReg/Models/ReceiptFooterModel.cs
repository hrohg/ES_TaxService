using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CashReg.Models
{
    /// <summary>
    /// Կտրոնի վերնագրի լոգոյի կարգավորման հարցումը (գործողության կոդ 8)
    /// </summary>
    public class RequestReceiptHeaderLogo
    {
        private readonly int _seq;
        private string _headerLogo;


        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get { return _seq; } }
        /// <summary>
        /// Լոգոյի պատկերը Base64 տեսքով
        /// </summary>
        public string headerLogo { get { return _headerLogo; } set { _headerLogo = value; } }
        /// <summary>
        /// Ստեղծում է հարցումը առանց լոգոյի
        /// </summary>
        /// <param name="value">Հարցման հերթական համարը</param>
        public RequestReceiptHeaderLogo(int value)
        {
            _seq = value;
        }
        /// <summary>
        /// Ստեղծում է հարցումը լոգոյով
        /// </summary>
        /// <param name="value">Հարցման հերթական համարը</param>
        /// <param name="logo">Լոգոյի պատկերը Base64 տեսքով</param>
        public RequestReceiptHeaderLogo(int value, string logo)
        {
            _seq = value;
            headerLogo = logo;
        }
    }
}
