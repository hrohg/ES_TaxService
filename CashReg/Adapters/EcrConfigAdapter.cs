using CashReg.Helper;
using CashReg.Interfaces;
using System;
using System.Collections.Generic;

namespace CashReg.Adapters
{

    public class EcrConfigAdapter : EcrAdapterBase
    {
        public EcrConfigAdapter(IEcrSettings ecrSettings, Action<string> messageCallback, Action<Exception> exceptionCallback) : base(ecrSettings, messageCallback, exceptionCallback)
        {

        }

        #region Ecr configuration
        /// <summary>
        /// 4.6.3 ՀԴՄ էջագլխի և էջատակի կարգավորում
        /// </summary>
        public bool ConfigureReceiptHeaderFooter(IEnumerable<ReceiptHeader> headers, IEnumerable<ReceiptHeader> footers)
        {
            bool pr = false;
            try
            {
                if (Manager.OperatorLogin())
                {
                    pr = Manager.ConfigureReceiptHeaderFooter(headers, footers);
                }
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return pr;
        }

        /// <summary>
        /// 4.6.4 ՀԴՄ էջագլխի կարգավորում (Լոգո)
        /// </summary>
        /// <param name="bmpBytes">BMP ֆայլի բայթերը (առավելագույնը 4 բիտ գույն)</param>
        /// <returns></returns>
        public bool ConfigureReceiptLogo(byte[] bmpBytes)
        {
            bool pr = false;
            try
            {
                if (Manager.OperatorLogin())
                {
                    pr = Manager.ConfigureReceiptLogo(bmpBytes);
                }
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return pr;
        }

        /// <summary>
        /// 4.7 ՀԴՄ համաժամանակեցում
        /// </summary>
        public bool EcrSyncronization()
        {
            bool pr = false;
            try
            {
                if (Manager.OperatorLogin())
                {
                    pr = Manager.SyncEcr();
                }
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return pr;
        }        
        #endregion
    }
}
