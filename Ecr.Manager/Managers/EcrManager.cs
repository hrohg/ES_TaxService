using System;
using System.Collections.Generic;
using System.Linq;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Managers;
using CashReg.Models;
using TaxServiceInvoices.Helper;
using TaxServiceInvoices.Managers;
using CashReg.Adapters;
using Ecr.Manager.Interfaces;
using System.Drawing;
using Ecr.Manager.ViewModels;
using Ecr.Manager.Views;
using System.Windows.Forms;
using Ecr.Manager.WinForm.Controls;
using CashReg;
using static CashReg.Helper.EcrResponse;


//[assembly: CLSCompliant(true)]
namespace Ecr.Manager.Managers
{
    /// <summary>
    /// EcrServer
    /// </summary>
    //[ComVisible(true)]
    public class EcrManager : IEcrManager
    {
        public event OnMessageDelegate OnMessageEvent;
        public event OnErrorDelegate OnErrorEvent;

        protected Action<string> asyncCallback;
        protected IEcrSettings EcrSettings;
        protected EcrAdapterBase EcrAdapter;
        public EcrResponse Result { get; private set; }

        #region Log
        /// <summary>
        /// Միացնում է լոգը նշված ֆայլում (լռելյայն անջատված է)։
        /// Ազդում է ամբողջ պրոցեսի վրա։
        /// </summary>
        /// <param name="logFilePath">Լոգ ֆայլի հասցե</param>
        public void EnableLog(string logFilePath)
        {
            EcrLogger.Enable(logFilePath);
        }

        /// <summary>
        /// Անջատում է լոգը
        /// </summary>
        public void DisableLog()
        {
            EcrLogger.Disable();
        }

        /// <summary>
        /// true, եթե լոգը միացված է
        /// </summary>
        public bool IsLogEnabled { get { return EcrLogger.IsEnabled; } }
        #endregion Log

        public EcrManager(IEcrSettings ecrSettings)
        {
            EcrSettings = ecrSettings;
        }

        #region Internal Methods

        [STAThread]
        private int GetTicketData(string crn)
        {
            var vm = new ReturnTicketViewModel(EcrSettings, crn);
            var returnTicket = new ReturnTicketWindow(vm);
            returnTicket.ShowDialog();
            // Պատուհանը DialogResult չի դնում, արդյունքը վերցնում ենք ViewModel-ից.
            // Վերադարձ չի կատարվել՝ օգտագործողը փակել է պատուհանը
            Result = vm.Result ?? new EcrResponse(ResponseCodes.CanceledByUser);
            if (asyncCallback != null) { asyncCallback(Result.Description); }
            return (int)Result.Code;
        }
        protected void OnError(string message, string title)
        {
            MessageManager.ShowMessage(message, title);
            OnError(new Exception(message));
        }
        protected void OnMessage(string message)
        {
            var handler = OnMessageEvent;
            if (handler != null) handler(message);
        }
        protected void OnError(Exception ex)
        {
            var handler = OnErrorEvent;
            if (handler != null) handler(ex);
        }
        #endregion

        #region External Methods 

        #region Connections
        /// <summary>
        /// Կապի ստուգում
        /// </summary>
        /// <returns></returns>
        public bool TryConnection()
        {
            var result = new EcrConnectionAdapter(EcrSettings, OnMessage, OnError).TryConnection();

            return result;
        }

        /// <summary>
        /// ECR ծառայության (սերվերի) և դրա միջոցով ՀԴՄ-ի կապի ստուգում՝ կարգավորումների Ip:Port-ով։
        /// Արդյունքի տեքստը գալիս է OnMessageEvent-ով, կոդը՝ Result-ում։
        /// </summary>
        /// <returns>true, եթե ծառայությունը հասանելի է, և ՀԴՄ-ն կապի մեջ է</returns>
        public bool TryEcrConnection()
        {
            EcrAdapter = new EcrConnectionAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrConnectionAdapter)EcrAdapter).TryEcrConnection();
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public bool TryOperatorLogin()
        {
            EcrAdapter = new EcrConnectionAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrConnectionAdapter)EcrAdapter).TryOperatorLogin();
            Result = EcrAdapter.Result;
            return result;
        }
        #endregion Connections        

        #region Print        
        /// <summary>
        /// 4.5.4 ՀԴՄ կտրոնի տպում
        /// Advanced Register method
        /// </summary>
        /// <param name="productItems"></param>
        /// <param name="paid"></param>
        /// <param name="tickedAdditonalData"></param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReceiptTicket(List<IEcrProduct> productItems, IEcrPaid paid, IEcrTickedAdditonalData tickedAdditonalData)
        {
            // tickedAdditonalData-ն կարող է լինել null (օր․՝ Excel-ից տպելիս)՝ լրացուցիչ տվյալներ չկան
            if (tickedAdditonalData != null && !string.IsNullOrEmpty(tickedAdditonalData.PartnerTin) && paid.PaidAmount > 0)
            {
                MessageManager.ShowMessage("Իրավաբանական անձանց կանխիկ վաճառքն արգելված է: ՀԴՄ կտրոնի տպումը դադարեցվել է:", "ՀԴՄ կտրոնի տպում");
                return null;
            }

            if (!TrySelectPaymentSystem(paid, "ՀԴՄ կտրոնի տպում"))
            {
                return null;
            }

            EcrAdapter = new EcrPrintTicketAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrPrintTicketAdapter)EcrAdapter).PrintReceiptTicket(productItems, paid, tickedAdditonalData);
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// 4.5.4 ՀԴՄ կանխավճարի կտրոնի տպում (mode = 3)։
        /// Եթե գումար փոխանցված չէ (paid-ը null է կամ կանխիկ և անկանխիկ գումարները 0 են),
        /// բացվում է կանխավճարի պատուհանը, որտեղ օգտվողը լրացնում է տվյալները (կանչել STA thread-ից)։
        /// </summary>
        /// <param name="paid">Կանխավճարի գումարները (կանխիկ, անկանխիկ) և վճարային համակարգը կամ null</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի, դադարեցման կամ չեղարկման դեպքում</returns>
        public ResponseReceiptModel PrintPrepaymentTicket(IEcrPaid paid, string partnerTin)
        {
            if (paid == null || ((paid.PaidAmount ?? 0) == 0 && (paid.PaidAmountCard ?? 0) == 0))
            {
                return ShowPrepaymentWindow(paid, partnerTin);
            }

            if (!string.IsNullOrEmpty(partnerTin) && paid.PaidAmount > 0)
            {
                MessageManager.ShowMessage("Իրավաբանական անձանց կանխիկ վաճառքն արգելված է: Կանխավճարի կտրոնի տպումը դադարեցվել է:", "Կանխավճարի կտրոնի տպում");
                return null;
            }

            if (!TrySelectPaymentSystem(paid, "Կանխավճարի կտրոնի տպում"))
            {
                return null;
            }

            EcrAdapter = new EcrPrintTicketAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrPrintTicketAdapter)EcrAdapter).PrintPrepaymentTicket(paid, partnerTin);
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// 4.5.4 ՀԴՄ պարզ կտրոնի տպում (mode = 1)՝ բաժնով, առանց ապրանքների։
        /// Գումարները փոխանցվում են paid-ի դաշտերով (կանխիկ, անկանխիկ, մասնակի վճարում, կանխավճարի օգտագործում)։
        /// </summary>
        /// <param name="dep">ՀԴՄ-ի բաժնի համարը, null՝ վերցվում է կարգավորումների գանձապահի բաժինը (CashierDepartment)</param>
        /// <param name="paid">Վճարված գումարները և վճարային համակարգը</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի կամ դադարեցման դեպքում</returns>
        public ResponseReceiptModel PrintSimpleTicket(int? dep, IEcrPaid paid, string partnerTin)
        {
            if (paid == null)
            {
                return null;
            }

            var department = dep ?? (EcrSettings != null && EcrSettings.CashierDepartment != null ? EcrSettings.CashierDepartment.Id : (int?)null);
            if (department == null)
            {
                Result = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                MessageManager.ShowMessage("Պարզ կտրոնի բաժինը նշված չէ, և կարգավորումներում գանձապահի բաժին չկա: Պարզ կտրոնի տպումը դադարեցվել է:", "Պարզ կտրոնի տպում");
                return null;
            }

            if (!string.IsNullOrEmpty(partnerTin) && paid.PaidAmount > 0)
            {
                MessageManager.ShowMessage("Իրավաբանական անձանց կանխիկ վաճառքն արգելված է: Պարզ կտրոնի տպումը դադարեցվել է:", "Պարզ կտրոնի տպում");
                return null;
            }

            if (!TrySelectPaymentSystem(paid, "Պարզ կտրոնի տպում"))
            {
                return null;
            }

            EcrAdapter = new EcrPrintTicketAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrPrintTicketAdapter)EcrAdapter).PrintSimpleTicket(department.Value, paid, partnerTin);
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// Կանխավճարի կտրոնի պատուհանի ցուցադրում (4.5.4, mode = 3)՝ գումարները մուտքագրելու համար։
        /// ՀՎՀՀ-ն նախապես լրացվում է փոխանցված արժեքով, useExtPos-ը և վճարային համակարգը վերցվում են paid-ից։
        /// Պատուհանը փակվում է հաջող տպումից կամ «Չեղարկել»-ից հետո։
        /// </summary>
        /// <param name="paid">useExtPos-ի և վճարային համակարգի աղբյուր կամ null</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null, եթե կտրոն չի տպվել (Result-ում՝ CanceledByUser, եթե տպում չի փորձվել)</returns>
        [STAThread]
        private ResponseReceiptModel ShowPrepaymentWindow(IEcrPaid paid, string partnerTin)
        {
            var vm = new PrepaymentViewModel(this, partnerTin, paid != null && paid.UseExtPos, paid != null ? paid.PaymentSystem : null);
            var window = new PrepaymentWindow(vm);
            window.ShowDialog();
            // Պատուհանը DialogResult չի դնում, արդյունքը վերցնում ենք ViewModel-ից.
            // Տպում չի փորձվել՝ օգտագործողը փակել է պատուհանը
            Result = vm.Result ?? new EcrResponse(ResponseCodes.CanceledByUser);
            return vm.Response;
        }

        /// <summary>
        /// Անկանխիկ վճարման դեպքում (եթե արտաքին POS չէ և վճարային համակարգը նշված չէ)
        /// ստանում է ՀԴՄ վճարային համակարգերը և, եթե մեկից ավելի են, տալիս է ընտրել։
        /// </summary>
        /// <param name="paid">Վճարման տվյալներ, որոնց PaymentSystem-ը լրացվում է ընտրությամբ</param>
        /// <param name="caption">Սխալի պատուհանի վերնագիր</param>
        /// <returns>false, եթե տպումը պետք է դադարեցվի</returns>
        private bool TrySelectPaymentSystem(IEcrPaid paid, string caption)
        {
            if (paid.PaidAmountCard.HasValue && paid.PaidAmountCard > 0 && !paid.UseExtPos && paid.PaymentSystem == null)
            {
                List<PaymentSystem> paymentSystems = GetPaymentSystems();
                if (Result.Code != ResponseCodes.Ok)
                {
                    OnError("ՀԴՄ-ից վճարային համակարգերի ցանկը ստանալ հնարավոր չէ: ՀԴՄ կտրոնի տպումը դադարեցվել է:", caption);
                    return false;
                }

                if (paymentSystems.Count > 1)
                {
                    PaymentSystemModel paymentSystem = null;

                    var paymentSystemModels = SelectItemsManager.SelectItem(paymentSystems);

                    if (paymentSystemModels == null || !paymentSystemModels.Any())
                    {
                        OnError("Անկանխիկ վճարային համակարգ ընտրված չէ: ՀԴՄ կտրոնի տպումը դադարեցվել է:", caption);
                        return false;
                    }
                    paymentSystem = paymentSystemModels.FirstOrDefault();
                    paid.PaymentSystem = paymentSystem != null ? paymentSystem.Code : (int?)null;
                }
            }
            return true;
        }

        /// <summary>
        /// 4.5.5 ՀԴՄ վերջին կտրոնի կրկնօրինակի տպում
        /// Այս հրահանգը տպում է վերջին կտրոնի կրկնօրինակը ներառյալ էջագլուխն ու էջատակը:
        /// </summary>
        /// <param name="getResponse">Չի օգտագործվում, պահված է համատեղելիության համար (4.5.5-ը պատասխանի մարմին չունի)</param>
        /// <returns></returns>
        public bool PrintReceiptLatestCopy(bool getResponse = true)
        {
            EcrAdapter = new EcrPrintTicketAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrPrintTicketAdapter)EcrAdapter).PrintReceiptLatestCopy();
            Result = EcrAdapter.Result;
            return result;
        }
        #endregion

        #region Return ticket
        /// <summary>
        /// 4.5.6 ՀԴՄ վերադարձվող կտրոնի ստացում
        /// </summary>
        /// <param name="returnTicketValue"></param>
        /// <returns></returns>
        public ReturnReceiptResponseModel GetReceiptReturnTicket(string returnTicketValue, string crn = null)
        {
            EcrAdapter = new EcrReturnTicketAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrReturnTicketAdapter)EcrAdapter).GetReceiptReturnTicket(returnTicketValue, crn ?? EcrSettings.Crn);
            Result = EcrAdapter.Result;
            // Ադապտերը կապը չի փակում, փակում ենք այստեղ (logout + disconnect)
            EcrAdapter.Dispose();
            // Պատուհան չենք բացում. արդյունքը փոխանցվում է OnMessageEvent-ով, կանչողն ինքն է որոշում՝ ինչպես ցույց տալ
            // (վերադարձի պատուհանը այս մեթոդը չի օգտագործում և հաղորդագրությունները ցույց է տալիս ինքը)
            OnMessage(Result.Description);
            return result;
        }

        /// <summary>
        ///  4.5.4 ՀԴՄ կտրոնի վերադարձ
        /// </summary>
        public void PrintReceiptReturnTicket(Action<string> callback = null)
        {
            asyncCallback = callback;
            GetTicketData(EcrSettings.Crn);
        }

        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում (օգտագործվում է EsMarket-ից)։
        /// returnItemsList = null՝ ամբողջական վերադարձ, հակառակ դեպքում՝ մասնակի վերադարձ,
        /// որը ստուգվում է ReturnReceiptManager-ով նախքան ՀԴՄ-ին ուղարկելը։
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կտրոնի համար</param>
        /// <param name="returnItemsList">Վերադարձվող ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid">Մասնակի վերադարձի գումարներ</param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReceiptReturnTicket(int ticketNumber, IEcrReturnItem[] returnItemsList, EcrPaid paid)
        {
            return PrintReceiptReturnTicket(ticketNumber, returnItemsList, paid, null);
        }

        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում արդեն ստացված կտրոնով (GetReceiptReturnTicket)։
        /// Մասնակի վերադարձը ստուգվում է փոխանցված կտրոնով՝ առանց 4.5.6-ը ՀԴՄ-ին կրկին ուղարկելու,
        /// իսկ վերադարձվող կտրոնի համարը վերցվում է կտրոնի rseq-ից (ինչպես վերադարձի պատուհանում)։
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կտրոնի համար (օգտագործվում է, եթե ticket-ը null է)</param>
        /// <param name="returnItemsList">Վերադարձվող ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid">Մասնակի վերադարձի գումարներ</param>
        /// <param name="ticket">Նույն համարով արդեն ստացված կտրոնը, null՝ կտրոնը կստացվի ՀԴՄ-ից</param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReceiptReturnTicket(int ticketNumber, IEcrReturnItem[] returnItemsList, EcrPaid paid, IReturnReceiptResponseModel ticket)
        {
            var returnTicketId = ticket != null ? (int)ticket.rseq : ticketNumber;
            EcrReturnTicketAdapter ecrAdapter = new EcrReturnTicketAdapter(EcrSettings, OnMessage, OnError);
            ResponseReceiptModel result = ecrAdapter.PrintReceiptReturnTicket(returnTicketId, returnItemsList, paid, null, ticket);
            Result = ecrAdapter.Result;
            return result;
        }

        /// <summary>
        /// 4.5.7 Կանխավճարի կտրոնի վերադարձ։
        /// Եթե գումար փոխանցված է, կտրոնը ստացվում է ՀԴՄ-ից (4.5.6) և ստուգվում է, որ այն կանխավճարի կտրոն է,
        /// և վերադարձվող գումարները չեն գերազանցում կտրոնի կանխիկ և անկանխիկ մասերը։
        /// Եթե գումար փոխանցված չէ (paid-ը null է կամ կանխիկ և անկանխիկ գումարները 0 են), բացվում է
        /// կանխավճարի վերադարձի պատուհանը (կանչել STA thread-ից)։
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կանխավճարի կտրոնի համար (պատուհանում՝ նախապես լրացվում է, եթե 0-ից մեծ է)</param>
        /// <param name="paid">Վերադարձվող գումարները (կանխիկ, անկանխիկ) կամ null</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի, դադարեցման կամ չեղարկման դեպքում</returns>
        public ResponseReceiptModel PrintPrepaymentReturnTicket(int ticketNumber, IEcrPaid paid, string crn = null)
        {
            if (paid == null || ((paid.PaidAmount ?? 0) == 0 && (paid.PaidAmountCard ?? 0) == 0))
            {
                return ShowPrepaymentReturnWindow(ticketNumber, crn);
            }

            EcrReturnTicketAdapter ecrAdapter = new EcrReturnTicketAdapter(EcrSettings, OnMessage, OnError);
            ResponseReceiptModel result = ecrAdapter.PrintPrepaymentReturnTicket(ticketNumber, paid.PaidAmount, paid.PaidAmountCard, crn, null);
            Result = ecrAdapter.Result;
            return result;
        }

        /// <summary>
        /// Կանխավճարի վերադարձի պատուհանի ցուցադրում (4.5.6 + 4.5.7)։
        /// CRN-ը լրացվում է ինչպես կտրոնի վերադարձի պատուհանում (կարգավորումների Crn), կարելի է փոխել ձեռքով։
        /// Պատուհանը փակվում է հաջող վերադարձից կամ «Չեղարկել»-ից հետո։
        /// </summary>
        /// <param name="ticketNumber">Կտրոնի համարը՝ նախապես լրացնելու համար (0 կամ բացասական՝ դատարկ)</param>
        /// <param name="crn">ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null, եթե վերադարձ չի կատարվել (Result-ում՝ CanceledByUser, եթե վերադարձ չի փորձվել)</returns>
        [STAThread]
        private ResponseReceiptModel ShowPrepaymentReturnWindow(int ticketNumber, string crn)
        {
            var vm = new PrepaymentReturnViewModel(EcrSettings, string.IsNullOrEmpty(crn) ? EcrSettings.Crn : crn, ticketNumber > 0 ? ticketNumber : (int?)null);
            var window = new PrepaymentReturnWindow(vm);
            window.ShowDialog();
            // Պատուհանը DialogResult չի դնում, արդյունքը վերցնում ենք ViewModel-ից.
            // Վերադարձ չի փորձվել՝ օգտագործողը փակել է պատուհանը
            Result = vm.Result ?? new EcrResponse(ResponseCodes.CanceledByUser);
            return vm.Response;
        }

        //todo: unused, untested

        /// <summary>
        /// ՀԴՄ կտրոնի տպում Excel ֆայլից
        /// </summary>
        /// <param name="filePath"></param>
        /// <param name="addVat"></param>
        /// <param name="partnerTin"></param>
        /// <returns></returns>
        public bool PrintReceiptFromExcelFile(string filePath = null, bool addVat = true, IEcrTickedAdditonalData tickedAdditonalData = null)
        {
            //Get Product data
            var t = ExcelImportManager.ImportSaleInvoice(filePath, addVat);
            //Tuple<InvoiceModel, List<InvoiceItemsModel>> t = ExcelImportManager.ImportSaleInvoice(addVAT);
            if (t == null || t.Item1 == null || t.Item2 == null)
            {
                MessageManager.ShowMessage(
                    "Գործողությունն ընդհատված է։ \nՏվյալները կարդալու ժամանակ տեղի է ունեցել սխալ։ Տվյալները թերի են կամ ոչ Լիարժեք։",
                    "Գործողության ընդհատում");
                return false;
            }
            var invoice = t.Item1;
            var invoiceItems = t.Item2;
            if (invoiceItems.Any(s => string.IsNullOrEmpty(s.HcdCs)))
            {
                MessageManager.ShowMessage(string.Format("Գործողությունն ընդհատված է։ \nԱԴԳ կոդը բացակայում է ({0})։", invoiceItems.First(s => string.IsNullOrEmpty(s.HcdCs)).Description),
                    "Գործողության ընդհատում");
                return false;
            }
            if (MessageBox.Show("Տվյալները կարդացվել են հաջողությամբ։ \nԴուք ցանկանու՞մ եք տպել " + (invoice.Summ != null ?
                ((Math.Ceiling((decimal)invoice.Summ / 10) * 10) >= invoice.Summ ? (Math.Ceiling((decimal)invoice.Summ / 10) * 10) : (decimal)invoice.Summ).ToString("#,###") : "0") +
                                " դրամի հսկիչ դրամարկղային կտրոն", "Հարցում", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes)
            {
                while (true)
                {
                    var response = PrintReceiptTicket(invoiceItems.Select(s =>
                                (IEcrProduct)new EcrProduct(s.Code, s.Description, s.Mu)
                                {
                                    qty = s.Quantity ?? 0,
                                    price = s.Price ?? 0,
                                    adgCode = s.HcdCs,
                                }).ToList(),
                                new EcrPaid { PaidAmount = invoice.Summ != null ? (int)(Math.Ceiling((decimal)invoice.Summ / 10) * 10) : 0 }, tickedAdditonalData);
                    if (Result.Code == ResponseCodes.Ok)
                    {
                        MessageManager.ShowMessage(
                            "Հսկիչ դրամարկղային կտրոնի տպումն իրականացվել է հաջողությամբ։ \nԽնդրում ենք վերցնել հսկիչ դրամարկղային կտրոնը։",
                            "Տեղեկացում");
                        return true;
                    }
                    else
                    {
                        if (MessageBox.Show(
                            "Սխալ։" + " (error code " + Result + ")" +
                            " \nՀսկիչ դրամարկղային կտրոնի տպումն ընդհատվել է։ \nՏպե՞լ ևս մեկ անգամ։",
                            "Տեղեկացում",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        {
                            return false;
                        }
                    }
                }
            }
            return false;
        }
        #endregion Return ticket

        /// <summary>
        /// 4.5.1  ՀԴՄ օպերատորների և բաժինների ստացում
        /// </summary>
        /// <returns></returns>
        public UsersAndDepartments GetUsersDepsList()
        {
            EcrAdapter = new EcrDataAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrDataAdapter)EcrAdapter).GetUsersDepsList();
            Result = EcrAdapter.Result;
            return result;
        }

        #region 4.5.8 Cash receipts or withdrawal

        /// <summary>
        /// 4.5.8 Կանխիկի մուտք
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="description"></param>
        /// <returns></returns>
        public bool SetCashReceipt(double amount, string description)
        {
            EcrAdapter = new EcrCashWithdrawalAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrCashWithdrawalAdapter)EcrAdapter).SetCash(IsCashInEnum.CashInReceipt, amount, description);
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// 4.5.8 Կանխիկի ելք
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="description"></param>
        /// <returns></returns>
        public bool SetCashWithdrawal(double amount, string description)
        {
            EcrAdapter = new EcrCashWithdrawalAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrCashWithdrawalAdapter)EcrAdapter).SetCash(IsCashInEnum.CashWithdrawal, amount, description);
            Result = EcrAdapter.Result;
            return result;
        }
        #endregion

        /// <summary>
        /// 4.6 Սարքի ամսաթվի և ժամի ստացում
        /// </summary>
        /// <returns></returns>
        public string GetEcrDateTime()
        {
            EcrAdapter = new EcrDataAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrDataAdapter)EcrAdapter).GetEcrDateTime();
            Result = EcrAdapter.Result;
            return result;
        }

        #region 4.6.1 Blank ticket

        /// <summary>
        /// 4.6.1 Կտրոնի ձևանմուշի տպում
        /// </summary>
        public void PrintBlankTicket()
        {
            EcrAdapter = new EcrPrintTicketAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrPrintTicketAdapter)EcrAdapter).PrintBlankTicket();
            Result = EcrAdapter.Result;
        }

        #endregion Print blank

        #region 4.6.2 Report

        /// <summary>
        /// 4.6.2 ՀԴՄ հաշվետվության տպում
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// </summary>
        /// <param name="report"></param>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <returns></returns>
        public bool GetReport(ReportType report, long startDate, long endDate)
        {
            EcrAdapter = new EcrReportAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrReportAdapter)EcrAdapter).GetReport(report, startDate, endDate);
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// ՀԴՄ հաշվետվության տպում
        /// </summary>
        /// <param name="report"></param>
        /// <returns></returns>
        public bool GetReport(ReportType report)
        {
            var dateIntermediateForm = new SelectDateIntermediateForm();
            if (dateIntermediateForm.ShowDialog() != DialogResult.OK)
            {
                Result = new EcrResponse(ResponseCodes.CanceledByUser);
                MessageManager.ShowMessage("Գործողությունն ընդհատվել է օգտագործողի կողմից։", "Գործողության ընդհատում");
                return false;
            }
            return GetReport(report, EcrConvert.ConvertDatetimeToUnixTimestamp(dateIntermediateForm.StartDate), EcrConvert.ConvertDatetimeToUnixTimestamp(dateIntermediateForm.EndDate));
        }

        /// <summary>
        /// ՀԴՄ X հաշվետվության տպում
        /// </summary>
        /// <returns></returns>
        public bool GetReportX()
        {
            return GetReport(ReportType.X);
        }

        /// <summary>
        /// ՀԴՄ X հաշվետվության տպում
        /// </summary>
        /// <param name="startDate">Սկիզբը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <param name="endDate">Ավարտը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <returns></returns>
        public bool GetReportX(long startDate, long endDate)
        {
            return GetReport(ReportType.X, startDate, endDate);
        }

        /// <summary>
        /// ՀԴՄ Z հաշվետվության տպում
        /// </summary>
        /// <returns></returns>
        public bool GetReportZ()
        {
            return GetReport(ReportType.Z);
        }

        /// <summary>
        /// ՀԴՄ Z հաշվետվության տպում
        /// </summary>
        /// <param name="startDate">Սկիզբը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <param name="endDate">Ավարտը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <returns></returns>
        public bool GetReportZ(long startDate, long endDate)
        {
            return GetReport(ReportType.Z, startDate, endDate);
        }
        #endregion

        /// <summary>
        /// 4.7 ՀԴՄ համաժամանակեցում
        /// </summary>
        public bool EcrSyncronization()
        {
            EcrAdapter = new EcrConfigAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrConfigAdapter)EcrAdapter).EcrSyncronization();
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// 4.8 ՀԴՄ սարքում առկա վճարային համակարգերի ցանկի ստացում
        /// (պահանջվում է ընթացիկ սեսիա)։
        /// </summary>
        /// <returns></returns>
        public List<PaymentSystem> GetPaymentSystems()
        {
            EcrDataAdapter ecrAdapter = new EcrDataAdapter(EcrSettings, OnMessage, OnError);
            PaymentSystemsModel result = ecrAdapter.GetPaymentSystems();
            Result = ecrAdapter.Result;
            ecrAdapter.Dispose();

            return result != null && result.PaymentSystems != null ? result.PaymentSystems.ToList() : new List<PaymentSystem>();
        }

        #region Ecr Configure
        /// <summary>
        /// 4.6.3 ՀԴՄ էջագլխի և էջատակի կարգավորում
        /// align: 1-ձախ, 2-կենտրոն, 3-աջ; fsize: 1-5
        /// </summary>
        /// <param name="headers">Էջագլխի տողեր</param>
        /// <param name="footers">Էջատակի տողեր</param>
        /// <returns></returns>
        public bool ConfigureReceiptHeaderFooter(List<ReceiptHeader> headers, List<ReceiptHeader> footers)
        {
            EcrAdapter = new EcrConfigAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrConfigAdapter)EcrAdapter).ConfigureReceiptHeaderFooter(headers, footers);
            Result = EcrAdapter.Result;
            return result;
        }

        /// <summary>
        /// 4.6.4 ՀԴՄ էջագլխի կարգավորում (Լոգո)
        /// Նկարը պետք է լինի BMP ձևաչափի և չպարունակի 4 բիտից ավել գույներ
        /// </summary>
        /// <param name="bmpBytes">BMP ֆայլի բայթերը</param>
        /// <returns></returns>
        public bool ConfigureReceiptLogo(byte[] bmpBytes)
        {
            EcrAdapter = new EcrConfigAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrConfigAdapter)EcrAdapter).ConfigureReceiptLogo(bmpBytes);
            Result = EcrAdapter.Result;
            return result;
        }
        #endregion

        /// <summary>
        /// 4.9 Մեկ eMark կոդի ստուգում
        /// </summary>
        /// <param name="emark">eMark կոդ (29-110 նիշ)</param>
        /// <returns></returns>
        public bool CheckEmark(string emark)
        {
            EcrAdapter = new EcrDataAdapter(EcrSettings, OnMessage, OnError);
            var result = ((EcrDataAdapter)EcrAdapter).CheckEmark(emark);
            Result = EcrAdapter.Result;
            return result;
        }

        #endregion
    }
}
