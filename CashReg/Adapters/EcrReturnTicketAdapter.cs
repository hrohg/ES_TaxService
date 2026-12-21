using System;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Managers;
using CashReg.Models;

namespace CashReg.Adapters
{
    /// <summary>
    /// Վերադարձի կտրոնների ադապտեր (4.5.3, 4.5.6, 4.5.7)։ Աշխատում է ReturnReceiptManager-ով
    /// </summary>
    public class EcrReturnTicketAdapter : EcrAdapterBase
    {
        #region Constructors
        /// <summary>
        /// Ստեղծում է վերադարձի ադապտերը և դրա ReturnReceiptManager-ը
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="messageCallback">Հաղորդագրությունների callback</param>
        /// <param name="exceptionCallback">Սխալների callback</param>
        public EcrReturnTicketAdapter(IEcrSettings ecrSettings, Action<string> messageCallback, Action<Exception> exceptionCallback) : base(ecrSettings, messageCallback, exceptionCallback)
        {

        }
        #endregion Constructors

        #region Internal methods
        /// <summary>
        /// Վերադարձի ադապտերը աշխատում է ReturnReceiptManager-ով՝ մասնակի վերադարձի ստուգման համար
        /// </summary>
        protected override RequestsManager GetRequestsManager(IEcrSettings ecrSettings)
        {
            return new ReturnReceiptManager(ecrSettings, MessageCallback, OnException);
        }
        #endregion Internal methods

        #region External methods

        #region return ticket

        /// <summary>
        /// 4.5.3 ՀԴՄ վերադարձվող կտրոնի ստացում
        /// </summary>
        /// <param name="returnTicketValue"></param>
        /// <param name="crn"></param>
        /// <returns></returns>
        public ReturnReceiptResponseModel GetReceiptReturnTicket(string returnTicketValue, string crn)
        {
            ReturnReceiptResponseModel returnReceipt = null;
            if (Manager.OperatorLogin())
            {
                returnReceipt = Manager.GetReturnReceipt(returnTicketValue, crn);
                Result = Manager.Response;
            }
            else
            {
                Result = Manager.Response;
            }
            return returnReceipt;
        }


        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում՝ կարգավորումների Crn-ով
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կտրոնի համար (4.5.6-ի receiptId)</param>
        /// <param name="returnItemsList">Մասնակի վերադարձի ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid">Մասնակի վերադարձի գումարներ</param>
        /// <returns>Տպված կտրոնի պատասխանը կամ null</returns>
        public ResponseReceiptModel PrintReceiptReturnTicket(int ticketNumber, IEcrReturnItem[] returnItemsList = null, EcrPaid paid = null)
        {
            return PrintReceiptReturnTicket(ticketNumber, returnItemsList, paid, null);
        }

        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կտրոնի համար (4.5.6-ի receiptId)</param>
        /// <param name="returnItemsList">Մասնակի վերադարձի ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid">Մասնակի վերադարձի գումարներ</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReceiptReturnTicket(int ticketNumber, IEcrReturnItem[] returnItemsList, EcrPaid paid, string crn)
        {
            return PrintReceiptReturnTicket(ticketNumber, returnItemsList, paid, crn, null);
        }

        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում արդեն ստացված կտրոնով
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կտրոնի համար (4.5.6-ի receiptId)</param>
        /// <param name="returnItemsList">Մասնակի վերադարձի ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid">Մասնակի վերադարձի գումարներ</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <param name="ticket">Նույն համարով և crn-ով արդեն ստացված կտրոնը (GetReceiptReturnTicket),
        /// մասնակի վերադարձի ստուգման համար՝ առանց լրացուցիչ 4.5.6 հարցման։ null՝ կտրոնը կստացվի ՀԴՄ-ից</param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReceiptReturnTicket(int ticketNumber, IEcrReturnItem[] returnItemsList, EcrPaid paid, string crn, IReturnReceiptResponseModel ticket)
        {
            ResponseReceiptModel responseReceipt = null;
            try
            {
                if (Manager.OperatorLogin())
                {
                    // Մասնակի վերադարձը ստուգվում է կտրոնի տվյալների նկատմամբ, նախքան ՀԴՄ-ին ուղարկելը
                    var returnManager = Manager as ReturnReceiptManager;
                    responseReceipt = returnItemsList != null && returnManager != null
                        ? returnManager.PrintPartialReturnReceipt(ticketNumber, returnItemsList, paid, crn, ticket)
                        : Manager.PrintReturnReceipt(ticketNumber, returnItemsList, paid, crn);
                }
            }
            finally
            {
                // Մուտքի ձախողման դեպքում էլ Result-ը պետք է պարունակի ՀԴՄ-ի սխալի կոդը
                Result = Manager.Response;
                Manager.Dispose();
            }
            return responseReceipt;
        }

        /// <summary>
        /// 4.5.7 Կանխավճարի կտրոնի վերադարձ
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կանխավճարի կտրոնի համար (4.5.6-ի receiptId)</param>
        /// <param name="cash">Վերադարձվող կանխիկ գումար</param>
        /// <param name="card">Վերադարձվող անկանխիկ գումար</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <param name="ticket">Նույն համարով և crn-ով արդեն ստացված կտրոնը (GetReceiptReturnTicket),
        /// ստուգման համար՝ առանց լրացուցիչ 4.5.6 հարցման։ null՝ կտրոնը կստացվի ՀԴՄ-ից</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի դեպքում</returns>
        /// <remarks>cash-ը և card-ը երկուսն էլ null՝ ամբողջական վերադարձ</remarks>
        public ResponseReceiptModel PrintPrepaymentReturnTicket(int ticketNumber, double? cash, double? card, string crn, IReturnReceiptResponseModel ticket)
        {
            ResponseReceiptModel responseReceipt = null;
            try
            {
                if (Manager.OperatorLogin())
                {
                    // Վերադարձը ստուգվում է կտրոնի տվյալների նկատմամբ, նախքան ՀԴՄ-ին ուղարկելը
                    var returnManager = Manager as ReturnReceiptManager;
                    responseReceipt = returnManager != null
                        ? returnManager.PrintPrepaymentReturnReceipt(ticketNumber, cash, card, crn, ticket)
                        : Manager.PrintPrepaymentReturnReceipt(ticketNumber, cash, card, crn);
                }
            }
            finally
            {
                // Մուտքի ձախողման դեպքում էլ Result-ը պետք է պարունակի ՀԴՄ-ի սխալի կոդը
                Result = Manager.Response;
                Manager.Dispose();
            }
            return responseReceipt;
        }
        #endregion Return ticket

        #endregion External methods
    }
}
