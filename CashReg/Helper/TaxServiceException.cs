using System;

namespace CashReg.Helper
{
    /// <summary>
    /// Հարկային ծառայության գործողության սխալ
    /// </summary>
    public class TaxServiceException : Exception
    {
        /// <summary>
        /// Ստեղծում է սխալը հաղորդագրությամբ
        /// </summary>
        /// <param name="message">Սխալի հաղորդագրությունը</param>
        public TaxServiceException(string message):base(message)
        {
            
        }
    }
}
