using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CashReg.Models
{
    /// <summary>
    /// Կազմակերպության տվյալները կտրոնի ցուցադրման համար
    /// </summary>
    public class EcrModel
    {
        #region External properties
        /// <summary>
        /// Կազմակերպության անվանումը
        /// </summary>
        public string CompanyName { get; private set; }
        /// <summary>
        /// Կազմակերպության հասցեն
        /// </summary>
        public string CompanyAddress { get; set; }
        /// <summary>
        /// Կազմակերպության ՀՎՀՀ-ն
        /// </summary>
        public string Tin { get; private set; }
        #endregion

        /// <summary>
        /// Ստեղծում է կազմակերպության տվյալները
        /// </summary>
        /// <param name="comapanyName">Կազմակերպության անվանումը (ներկայումս չի պահվում. CompanyName-ը մնում է null)</param>
        /// <param name="tin">Կազմակերպության ՀՎՀՀ-ն</param>
        public EcrModel(string comapanyName, string tin)
        {
            CompanyName = CompanyName;
            Tin = tin;
        }
    }
}
