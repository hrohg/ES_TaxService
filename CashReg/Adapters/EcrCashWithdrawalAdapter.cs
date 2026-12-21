using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Managers;
using System;

namespace CashReg.Adapters
{
    /// <summary>
    /// Կանխիկի մուտքի և ելքի ադապտեր (4.5.8)
    /// </summary>
    public class EcrCashWithdrawalAdapter : EcrAdapterBase
    {
        /// <summary>
        /// Ստեղծում է կանխիկի մուտքի և ելքի ադապտերը և դրա RequestsManager-ը
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="messageCallback">Հաղորդագրությունների callback</param>
        /// <param name="exceptionCallback">Սխալների callback</param>
        public EcrCashWithdrawalAdapter(IEcrSettings ecrSettings, Action<string> messageCallback, Action<Exception> exceptionCallback) : base(ecrSettings, messageCallback, exceptionCallback) { }


        #region Cash receipts or withdrawal    
        /// <summary>
        /// 4.5.8 Կանխիկի մուտք, կանխիկի ելք
        /// </summary>
        /// <param name="isCashIn"></param>
        /// <param name="amount"></param>
        /// <param name="description"></param>
        /// <returns></returns>
        public bool SetCash(IsCashInEnum isCashIn, double amount, string description)
        {
            Action<string> action = new Action<string>((message) => { if (ErrorCallback != null) ErrorCallback(new TaxServiceException(message)); });
            var manager = new CashManager(EcrSettings, MessageCallback, action);
            bool pr = false;
            try
            {
                pr = manager.SetCash(amount, isCashIn == IsCashInEnum.CashInReceipt, description);
            }
            finally
            {
                Result = manager.Response;
                manager.Dispose();
            }
            return pr;
        }
        #endregion
    }
}
