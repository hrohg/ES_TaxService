using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CashReg.Models
{
    /// <summary>
    /// Տպված կտրոնի պատասխանը ցուցադրման համար
    /// </summary>
    public class ResponseReceiptViewModel
    {
        /// <summary>
        /// ՀԴՄ-ի պատասխանը կտրոնի տպման հարցմանը
        /// </summary>
        public ResponseReceiptModel ResponseReceipt { get; set; }

        /// <summary>
        /// Ստեղծում է մոդելը կտրոնի պատասխանից
        /// </summary>
        /// <param name="responseReceipt">ՀԴՄ-ի պատասխանը</param>
        public ResponseReceiptViewModel(ResponseReceiptModel responseReceipt)
        {
            ResponseReceipt = responseReceipt;
        }
    }
}
