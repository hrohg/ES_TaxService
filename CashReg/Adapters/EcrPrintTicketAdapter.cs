using CashReg.Adapters;
using CashReg.Interfaces;
using CashReg.Models;
using System;
using System.Collections.Generic;


//[assembly: CLSCompliant(true)]
namespace CashReg
{
    /// <summary>
    /// EcrPrintTicketAdapter
    /// </summary>
    //[ComVisible(true)]
    public class EcrPrintTicketAdapter : EcrAdapterBase
    {
        #region Internal properties        

        #endregion

        #region External properties
        /// <summary>
        /// Գրադարանի տարբերակը
        /// </summary>
        public string Version
        {
            get { return _version; }
        }
        /// <summary>
        /// Գրադարանի մասին տեքստը
        /// </summary>
        public string About
        {
            get { return _aboutVersion; }
        }
        /// <summary>
        /// Հեղինակը
        /// </summary>
        public string Author
        {
            get { return _author; }
        }
        /// <summary>
        /// Հեղինակի կոնտակտները
        /// </summary>
        public string Contacts
        {
            get { return _authorContacts; }
        }
        #endregion

        #region Constructors
        /// <summary>
        ///
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="messageCallback">Հաղորդագրությունների callback</param>
        /// <param name="exceptionCallback">Սխալների callback</param>
        public EcrPrintTicketAdapter(IEcrSettings ecrSettings, Action<string> messageCallback, Action<Exception> exceptionCallback) : base(ecrSettings, messageCallback, exceptionCallback)
        {

        }
        #endregion       

        #region External methods

        /// <summary>
        /// ՀԴՄ կտրոնի տպում
        /// </summary>
        /// <param name="productItems"></param>
        /// <param name="paid"></param>
        /// <param name="tickedAdditonalData">Լրացուցիչ տվյալներ (գնորդի ՀՎՀՀ, emark կոդեր) կամ null</param>
        /// <returns></returns>
        //[ComVisible(true)]
        public ResponseReceiptModel PrintReceiptTicket(List<IEcrProduct> productItems, IEcrPaid paid, IEcrTickedAdditonalData tickedAdditonalData)
        {
            ResponseReceiptModel responseReceiptModel = null;
            try
            {
                if (Manager.OperatorLogin())
                {
                    responseReceiptModel = Manager.PrintReceiptTicket(productItems, paid, tickedAdditonalData);
                    //OnMessage($"VerificationNumber: {responseReceiptModel.VerificationNumber}");
                }
            }
            catch (Exception ex)
            {
                throw new Exception(string.Format("Ecr print adapter (PrintReceiptTicket): {0}", ex.Message));
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return responseReceiptModel;
        }

        /// <summary>
        /// ՀԴՄ կանխավճարի կտրոնի տպում (mode = 3)
        /// </summary>
        /// <param name="paid">Կանխավճարի գումարները (կանխիկ, անկանխիկ) և վճարային համակարգը</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի դեպքում</returns>
        public ResponseReceiptModel PrintPrepaymentTicket(IEcrPaid paid, string partnerTin)
        {
            ResponseReceiptModel responseReceiptModel = null;
            try
            {
                if (Manager.OperatorLogin())
                {
                    responseReceiptModel = Manager.PrintPrepaymentTicket(paid, partnerTin);
                }
            }
            catch (Exception ex)
            {
                throw new Exception(string.Format("Ecr print adapter (PrintPrepaymentTicket): {0}", ex.Message));
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return responseReceiptModel;
        }

        /// <summary>
        /// ՀԴՄ պարզ կտրոնի տպում (mode = 1)
        /// </summary>
        /// <param name="dep">ՀԴՄ-ի բաժնի համարը</param>
        /// <param name="paid">Վճարված գումարները և վճարային համակարգը</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի դեպքում</returns>
        public ResponseReceiptModel PrintSimpleTicket(int dep, IEcrPaid paid, string partnerTin)
        {
            ResponseReceiptModel responseReceiptModel = null;
            try
            {
                if (Manager.OperatorLogin())
                {
                    responseReceiptModel = Manager.PrintSimpleTicket(dep, paid, partnerTin);
                }
            }
            catch (Exception ex)
            {
                throw new Exception(string.Format("Ecr print adapter (PrintSimpleTicket): {0}", ex.Message));
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return responseReceiptModel;
        }

        /// <summary>
        /// 4.5.2 ՀԴՄ վերջին կտրոնի կրկնօրինակի տպում
        /// </summary>
        /// <returns></returns>
        public bool PrintReceiptLatestCopy()
        {
            if (EcrSettings == null) { return false; }
            if (!Manager.OperatorLogin())
            {
                Result = Manager.Response;
                Manager.Disconnect();
                return false;
            }

            var result = Manager.PrintReceiptLatestCopy();
            Result = Manager.Response;
            Manager.Dispose();
            return result;
        }

        /// <summary>
        /// 4.6.1 Կտրոնի ձևանմուշի տպում
        /// </summary>
        /// <returns></returns>
        public bool PrintBlankTicket()
        {
            if (EcrSettings == null) { return false; }
            if (!Manager.OperatorLogin())
            {
                Result = Manager.Response;
                Manager.Disconnect();
                return false;
            }

            var result = Manager.PrintBlankTicket();
            Result = Manager.Response;
            Manager.Dispose();
            return result;
        }
        #endregion External methods
    }
}
