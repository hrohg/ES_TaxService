using System;
using System.Collections.Generic;
using System.Net.Sockets;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Models;
using Newtonsoft.Json;

namespace CashReg.Managers
{
    /// <summary>
    /// ՀԴՄ արձանագրության հարցումները (4.5–4.6). օպերատորի մուտք և ելք, կտրոններ, տվյալներ, կարգավորումներ
    /// </summary>
    public class RequestsManager : ManagerBase
    {
        #region protected ObjectMapper mapper;

        /// <summary>
        /// Գանձապահը (համար և PIN), որով կատարվում է օպերատորի մուտքը
        /// </summary>
        protected readonly IEcrCashier _ecrCashier;
        /// <summary>
        /// Գանձապահի բաժինը կարգավորումներից
        /// </summary>
        protected readonly IEcrDepartment _cashierDepartment;
        #endregion

        #region External properties
        /// <summary>
        /// true, եթե օպերատորի մուտքը հաջողվել է և սեսիայի բանալին ստացված է
        /// </summary>
        public bool IsOperatorLogin { get; private set; }
        #endregion

        #region Constructors
        /// <summary>
        /// Դատարկ մենեջեր՝ առանց կարգավորումների
        /// </summary>
        public RequestsManager()
            : base()
        { }
        /// <summary>
        /// Ստեղծում է մենեջերը։ Կարգավորումների կամ գանձապահի բացակայության դեպքում Response-ում գրում է EcrSettingsError կամ EcrCashierSettingsError
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="errorCallBack">Callback ՀԴՄ սխալների համար</param>
        /// <param name="exceptionCallBack">Callback ներքին սխալների համար</param>
        public RequestsManager(IEcrSettings ecrSettings, Action<string> errorCallBack, Action<string> exceptionCallBack)
            : base(ecrSettings, errorCallBack, exceptionCallBack)
        {
            if (ecrSettings == null)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrSettingsError);
                return;
            }
            _ecrCashier = ecrSettings.EcrCashier;
            _cashierDepartment = ecrSettings.CashierDepartment;
            if (_ecrCashier == null)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrCashierSettingsError);
            }
        }
        #endregion //Constructors

        #region Destructors
        /// <summary>
        /// Կատարում է օպերատորի ելք (եթե ՀԴՄ-ն արդեն չի անջատել կապը) և փակում կապը
        /// </summary>
        public override void Dispose()
        {
            if (IsOperatorLogin && Response != null && EcrResponse.IsConnectionClosedByEcr(Response.Code))
            {
                // ՀԴՄ-ն արդեն անջատել է կապը (4.10), logout-ը անիմաստ է
                IsOperatorLogin = false;
            }
            if (IsOperatorLogin)
            {
                OperatorLogout();
            }
            if (IsConnected)
            {
                Disconnect();
            }
        }
        #endregion //Destructors

        // Protected implementation of Dispose pattern.

        //Methods requests and responses

        #region Internal methods

        /// <summary>
        /// Կապի սխալի դեպքում՝ NetworkConnectionError, մնացածի դեպքում՝ UnknownError
        /// </summary>
        private static EcrResponse.ResponseCodes GetExceptionCode(Exception ex)
        {
            return ex is SocketException ? EcrResponse.ResponseCodes.NetworkConnectionError : EcrResponse.ResponseCodes.UnknownError;
        }

        private bool TryGetOperatorLogin()
        {
            if (!IsConnected)
            {
                // Պատճառը (կապի կամ կարգավորումների սխալ) արդեն գրված է Connect-ում
                return false;
            }

            var requestObject = new OperatorLoginModel.RequestOperatorLogin(_ecrCashier, Password);
            var requestModel = new EcrRequestModel(OP_OPS_LOGIN, requestObject, PasswordKey);
            var request = requestModel.GetRequest();
            try
            {
                Socket.Send(request, request.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, PasswordKey);
                if (!response.HasResponse)
                {
                    Response = new EcrResponse(response.ResponseCode);
                    SendError(Response.Code, "", null, response.GetResponseString);
                    return false;
                }
                receave = new byte[response.ResponseLength];
                ReceiveAll(receave);
                response.Response = receave;
                var session = response.GetResponse<Session>();
                SetSessionKey(Convert.FromBase64String(session.key));
                Response = new EcrResponse(response.ResponseCode);
                return IsOperatorLogin = SessionKey != null;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(GetExceptionCode(ex));
                SendError(Response.Code, "Login: " + ex.Message);
                return false;
            }
        }
        #endregion

        #region External methods

        #region Socket send receive method
        /// <summary>
        /// Ուղարկում է հարցումը socket-ով
        /// </summary>
        /// <param name="requestStream">Հարցման բայթերը</param>
        /// <returns>false, եթե ուղարկումը ձախողվել է</returns>
        public bool TrySendRequest(byte[] requestStream)
        {
            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        /// <summary>
        /// Կարդում է ճիշտ len բայթ socket-ից
        /// </summary>
        /// <param name="len">Բայթերի քանակը (լռելյայն՝ պատասխանի 11 բայթանոց գլխագիրը)</param>
        /// <returns>Բայթերը կամ null սխալի դեպքում</returns>
        public byte[] TryReceiveResponse(long len = 11)
        {
            try
            {
                var receave = new byte[len];
                ReceiveAll(receave);
                return receave;
            }
            catch (Exception)
            {
                return null;
            }
        }
        /// <summary>
        /// Կազմում է կապի ստուգման հարցումը (ներքին կոդ 202), կոդավորված գաղտնաբառի բանալիով
        /// </summary>
        /// <returns>Հարցման բայթերը</returns>
        public byte[] GetCheckEcrConnectionRequest()
        {
            var request = new EcrRequestModel((byte)EcrExecuiteActions.CheckEcrConnection, null, PasswordKey);
            return request.GetRequest();
        }
        //public T ParseResponce<T>(byte[] responseStream)
        //{
        //    if (responseStream == null) return default(T);
        //    var response = new EcrResponseModel(responseStream, PasswordKey);
        //    var value = response.GetResponse<T>();
        //    return value;
        //}
        /// <summary>
        /// Պատասխանի գլխագրից վերցնում է կոդը
        /// </summary>
        /// <param name="responseStream">Պատասխանի բայթերը կամ null</param>
        /// <returns>Արդյունքը. null-ի դեպքում՝ UNKNOWN_RESPONSE_CODE</returns>
        public EcrResponse GetResponce(byte[] responseStream)
        {
            var responceCode = EcrResponse.ResponseCodes.UnknownError;
            if (responseStream == null)
            {
                responceCode = EcrResponse.ResponseCodes.UNKNOWN_RESPONSE_CODE;
            }
            else
            { responceCode = new EcrResponseModel(responseStream, PasswordKey).ResponseCode; }

            return new EcrResponse(responceCode);
        }
        #endregion Request method

        /// <summary>
        /// Ուղարկում է կապի ստուգման հարցումը և արդյունքը գրում Response-ում (կապ չլինելու դեպքում՝ NetworkConnectionError)
        /// </summary>
        public void TryCheckEcrConnection()
        {
            if (!IsConnected)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.NetworkConnectionError);
                return;
            }
            if (TrySendRequest(GetCheckEcrConnectionRequest()))
            {
                var response = TryReceiveResponse();
                Response = GetResponce(response);
            }
            else
            {
                // Առանց սրա Response-ը կմնար Connect-ի Ok-ը
                Response = new EcrResponse(EcrResponse.ResponseCodes.NetworkConnectionError);
            }
        }

        /// <summary>
        /// 4.5.1 ՀԴՄ օպերատորների և բաժինների ստացում
        /// Այս հրահանգով հնարավոր է ստանալ ՀԴՄ-ի գործող և ակտիվ բոլոր օպերատորների և
        /// բաժինների ցանկը, ինչպես նաև օպերատորնորին կցված բաժինների ցանկ
        /// Կոդավորումը՝ գաղտնաբառով
        /// </summary>
        /// <returns></returns>
        public UsersAndDepartments GetOperatorsAndDeps()
        {
            var requestObject = new RequestGetOperatorsAndDeps(Password);
            var requestModel = new EcrRequestModel(OP_LIST_OPS_AND_DEPS, requestObject, PasswordKey);
            //OnLog(requestModel.GetRequestByJson);
            var request = requestModel.GetRequest();
            try
            {
                //OnLog(requestModel.GetRequestString);
                Socket.Send(request, request.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                //OnLog(EcrRequestModel.ConvertByteToString(receave));
                var response = new EcrResponseModel(receave, PasswordKey);
                Response = new EcrResponse(response.ResponseCode);
                //OnLog(ResponseCode.ToString());

                if (!response.HasResponse)
                {
                    SendError(Response.Code, "", null, response.GetResponseString);
                    return null;
                }
                receave = new byte[response.ResponseLength];
                ReceiveAll(receave);
                response.Response = receave;
                var responce = response.GetResponse<UsersAndDepartments>();
                return responce;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(GetExceptionCode(ex));
                SendError(Response.Code, "GetOperatorsAndDeps: " + ex.Message);
                return null;
            }

        }

        /// <summary>
        /// Օպերատորի մուտքի ստուգում
        /// </summary>
        /// <returns></returns>
        public bool TryOperatorLogin()
        {
            if (!OperatorLogin()) return false;
            OperatorLogout();
            return true;
        }

        /// <summary>
        /// 4.5.2 ՀԴՄ օպերատորորի մուտք
        /// Կոդավորումը՝ գաղտնաբառով
        /// </summary>
        /// <param></param>
        /// <returns></returns>
        public bool OperatorLogin()
        {
            if (!IsConnected)
            {
                Connect();
            }
            return TryGetOperatorLogin();
        }

        /// <summary>
        /// 4.5.3 Օպերատորի ելք (սեսիայի ընդհատում)
        /// Կոդավորումը՝ սեսիայի բանա լիով
        /// </summary>
        /// <param></param>
        /// <returns></returns>        
        public bool OperatorLogout()
        {
            if (!IsOperatorLogin) return true;
            var request = new EcrRequestModel(OP_OPS_LOGOUT, new RequestLogoff(++Seq), SessionKey).GetRequest();
            IsOperatorLogin = false;
            try
            {
                // 4.5.3 Logout-ին ՀԴՄ-ն պատասխան չի ուղարկում. պատասխանի սպասումը կախում էր գործողությունը
                // մինչև ՀԴՄ-ն կփակեր կապը (~60 վրկ)
                Socket.Send(request, request.Length, 0);
                return true;
            }
            catch (Exception)
            {
                // Կապն արդեն կտրված է, սեսիան ավարտված է. գործողության արդյունքն արդեն Response-ում է
                return false;
            }
        }

        /// <summary>
        /// 4.5.4 Կտրոնի տպում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        /// <param name="products"></param>
        /// <param name="paid"></param>
        /// <param name="ticketData"></param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReceiptTicket(IList<IEcrProduct> products, IEcrPaid paid, IEcrTickedAdditonalData ticketData)
        {
            if (products == null || paid == null)
            {
                return null;
            }
            var requestObject = new RequestPrintReceiptModel(++Seq)
            {
                paidAmount = paid.PaidAmount ?? 0,
                paidAmountCard = paid.PaidAmountCard ?? 0,
                partialAmount = paid.PartialAmount ?? 0,
                prePaymentAmount = paid.PrePaymentAmount ?? 0,
                mode = (int)InvoiceMode.ProductMode,
                useExtPOS = paid.UseExtPos,
                PaymentSystem = paid.PaymentSystem,
                // ticketData-ն կարող է լինել null՝ լրացուցիչ տվյալներ չկան
                partnerTin = ticketData != null ? ticketData.PartnerTin : null,
                eMarks = ticketData != null ? ticketData.EMarks : null,
            };
            foreach (var product in products)
            {
                //product.Dep = _cashierDepartment.Id;
                requestObject.Add(product);
            }
            return SendPrintReceiptRequest(requestObject);
        }

        /// <summary>
        /// 4.5.4 Կանխավճարի կտրոնի տպում (mode = 3, պահանջվում է ընթացիկ սեսիա)
        /// Կտրոնը ապրանքներ և emark կոդեր չի պարունակում. կանխավճարի գումարը փոխանցվում է
        /// paid.PaidAmount (կանխիկ) և paid.PaidAmountCard (անկանխիկ) դաշտերով։
        /// </summary>
        /// <param name="paid">Կանխավճարի գումարները (կանխիկ, անկանխիկ) և վճարային համակարգը</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի դեպքում</returns>
        public ResponseReceiptModel PrintPrepaymentTicket(IEcrPaid paid, string partnerTin)
        {
            if (paid == null)
            {
                return null;
            }
            var cash = paid.PaidAmount ?? 0;
            var card = paid.PaidAmountCard ?? 0;
            if (cash < 0 || card < 0 || cash + card <= 0)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "PrintPrepaymentTicket: Կանխավճարի գումարը պետք է լինի դրական, իսկ կանխիկ և անկանխիկ գումարները՝ ոչ բացասական:");
                return null;
            }
            var requestObject = new RequestPrintReceiptModel(++Seq)
            {
                paidAmount = cash,
                paidAmountCard = card,
                // Կանխավճարի կտրոնում մասնակի վճարում և կանխավճարի օգտագործում չի լինում
                partialAmount = 0,
                prePaymentAmount = 0,
                mode = (int)InvoiceMode.PrepaymentMode,
                useExtPOS = paid.UseExtPos,
                PaymentSystem = paid.PaymentSystem,
                partnerTin = string.IsNullOrWhiteSpace(partnerTin) ? null : partnerTin.Trim(),
                eMarks = null,
            };
            return SendPrintReceiptRequest(requestObject);
        }

        /// <summary>
        /// 4.5.4 Պարզ կտրոնի տպում (mode = 1, պահանջվում է ընթացիկ սեսիա)
        /// Կտրոնը ապրանքներ և emark կոդեր չի պարունակում. վաճառքը գրանցվում է նշված բաժնով,
        /// իսկ գումարը փոխանցվում է paid-ի դաշտերով (կանխիկ, անկանխիկ, մասնակի վճարում, կանխավճարի օգտագործում)։
        /// </summary>
        /// <param name="dep">ՀԴՄ-ի բաժնի համարը</param>
        /// <param name="paid">Վճարված գումարները և վճարային համակարգը</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի դեպքում</returns>
        public ResponseReceiptModel PrintSimpleTicket(int dep, IEcrPaid paid, string partnerTin)
        {
            if (paid == null)
            {
                return null;
            }
            if (dep <= 0)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "PrintSimpleTicket: Բաժնի համարը պետք է լինի դրական:");
                return null;
            }
            var cash = paid.PaidAmount ?? 0;
            var card = paid.PaidAmountCard ?? 0;
            var partial = paid.PartialAmount ?? 0;
            var prePayment = paid.PrePaymentAmount ?? 0;
            if (cash < 0 || card < 0 || partial < 0 || prePayment < 0 || cash + card + partial + prePayment <= 0)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "PrintSimpleTicket: Կտրոնի գումարը պետք է լինի դրական, իսկ վճարման գումարները՝ ոչ բացասական:");
                return null;
            }
            var requestObject = new RequestPrintReceiptModel(++Seq)
            {
                paidAmount = cash,
                paidAmountCard = card,
                partialAmount = partial,
                prePaymentAmount = prePayment,
                mode = (int)InvoiceMode.SimpleMode,
                dep = dep,
                useExtPOS = paid.UseExtPos,
                PaymentSystem = paid.PaymentSystem,
                partnerTin = string.IsNullOrWhiteSpace(partnerTin) ? null : partnerTin.Trim(),
                eMarks = null,
            };
            return SendPrintReceiptRequest(requestObject);
        }

        /// <summary>
        /// Կտրոնի տպման հարցման ուղարկում ՀԴՄ և պատասխանի ստացում (ապրանքներով, կանխավճարի կամ պարզ կտրոն)
        /// </summary>
        private ResponseReceiptModel SendPrintReceiptRequest(RequestPrintReceiptModel requestObject)
        {
            int errorPos = 0;
            try
            {
                var request = new EcrRequestModel(OP_PRINT_RECEIPT, requestObject, SessionKey);
                var requestStream = request.GetRequest();
                errorPos++;
                Socket.Send(requestStream, requestStream.Length, 0);
                errorPos++;
                var receave = new byte[11];
                ReceiveAll(receave);
                errorPos++;
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                errorPos++;
                if (!response.HasResponse)
                {
                    errorPos++;
                    SendError(response.ResponseCode, "Hasn't response.", request.GetRequestByJson, string.Empty);
                    Response = new EcrResponse(EcrResponse.ResponseCodes.EcrResponceException);
                    return null;
                }
                errorPos += 2;
                receave = new byte[response.ResponseLength];
                ReceiveAll(receave);
                errorPos++;
                response.Response = receave;
                var value = response.GetResponse<ResponseReceiptModel>();
                return value;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, string.Format("PrintReceipt (քայլ {0}): {1}", errorPos, ex.Message));
                SendException(requestObject.GetRequest());
                return null;
            }
        }

        /// <summary>
        /// 4.5.5 ՀԴՄ վերջին կտրոնի կրկնօրինակի տպում
        /// Այս հրահանգը տպում է վերջին կտրոնի կրկնօրինակը ներառյալ էջագլուխն ու էջատակը:
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// </summary>
        /// <param></param>
        /// <returns></returns>
        public bool PrintReceiptLatestCopy()
        {
            var requestObject = new RequestPrintReceiptLatestCopy(++Seq);
            var request = new EcrRequestModel(OP_PRINT_LAST_RECEIPT, requestObject, SessionKey);
            var requestStream = request.GetRequest();
            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                return Response.Code == EcrResponse.ResponseCodes.Ok;
            }
            catch (Exception ex)
            {
                // Առանց սրա Response-ը կմնար login-ի Ok-ը, և ձախողումը կերևար որպես հաջողություն
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "PrintReceiptLatestCopy: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 4.5.6 ՀԴՄ վերադարձվող կտրոնի ստացում
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// </summary>
        /// <param name="returnTicketValue"></param>
        /// <param name="crn"></param>
        /// <returns></returns>
        public ReturnReceiptResponseModel GetReturnReceipt(string returnTicketValue, string crn)
        {
            if (SessionKey == null)
            {
                return null;
            }
            try
            {
                var requestObject = new ReturnReceiptRequestModel(++Seq, returnTicketValue, crn);
                var request = new EcrRequestModel(OP_GET_RECEIPT_DATA, requestObject, SessionKey);
                var requestStream = request.GetRequest();
                var receave = new byte[11];
                Socket.Send(requestStream, requestStream.Length, 0);
                ReceiveAll(receave);

                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                if (!response.HasResponse)
                {
                    return null;
                }
                receave = new byte[response.ResponseLength];
                ReceiveAll(receave);
                response.Response = receave;

                var value = response.GetResponse<ReturnReceiptResponseModel>();
                return value;
            }
            catch (TimeoutException ex)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.NetworkConnectionError);
                SendError(Response.Code, ex.Message);
                return null;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrResponceException);
                SendError(Response.Code, "GetReturnReceipt: " + ex.Message);

                return null;
            }
        }
        //public ReturnReceiptResponseModel GetReturnTicket(string returnTicketValue, string crn)
        //{
        //    if (SessionKey == null) { return null; }
        //    var requestObject = new GetReturnReceiptRequestModel(++Seq, returnTicketValue, crn);
        //    var request = new EcrRequestModel(OP_PRINT_RECEIPT, requestObject, SessionKey);
        //    MessageBox.Show(request.RequestToHex, "", MessageBoxButtons.YesNoCancel);
        //    var requestStream = request.GetRequest();
        //    try
        //    {
        //        Socket.Send(requestStream, requestStream.Length, 0);
        //        var receave = new byte[11];
        //        Socket.Receive(receave);
        //        var response = new EcrResponseModel(receave, SessionKey);
        //        Response = response.ResponseCode;

        //        if (!response.HasResponse)
        //        {
        //            SendError(response.ResponseCode, "", request.GetRequestByJson, response.GetResponseJson.ToString());
        //            return null;
        //        }

        //        if (!response.HasResponse) { return null; }
        //        receave = new byte[response.ResponseLength];
        //        Socket.Receive(receave);
        //        response.Response = receave;
        //        var value = response.GetResponse<ReturnReceiptResponseModel>();
        //        return value;
        //    }
        //    catch (Exception ex)
        //    {
        //        SendException("PrintReturnTicket: " + ex.Message);
        //        return null;
        //    }
        //}

        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// </summary>
        /// <param name="returnTicketValue"></param>
        /// <param name="returnItemsList">Վերադարձվող ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid"></param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReturnReceipt(int returnTicketValue, IEcrReturnItem[] returnItemsList, EcrPaid paid)
        {
            return PrintReturnReceipt(returnTicketValue, returnItemsList, paid, null);
        }

        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// </summary>
        /// <param name="returnTicketValue">Վերադարձվող կտրոնի համար</param>
        /// <param name="returnItemsList">Մասնակի վերադարձի ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid">Մասնակի վերադարձի գումարներ (կանխիկ, անկանխիկ, կանխավճար)</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <returns></returns>
        public ResponseReceiptModel PrintReturnReceipt(int returnTicketValue, IEcrReturnItem[] returnItemsList, EcrPaid paid, string crn)
        {
            if (!IsConnected)
            {
                return null;
            }

            // Գումարներն ուղարկվում են միայն մասնակի վերադարձի դեպքում (ձեռնարկ 4.5.7)
            double? cashAmountForReturn = null, cardAmountForReturn = null;
            decimal? prePaymentAmountForReturn = null;
            if (returnItemsList != null)
            {
                cashAmountForReturn = paid != null ? paid.PaidAmount ?? 0 : 0;
                cardAmountForReturn = paid != null ? paid.PaidAmountCard ?? 0 : 0;
                // Կանխավճարի դաշտն ուղարկվում է միայն դրական գումարի դեպքում (null՝ ինչպես նախկինում),
                // կանխավճար չօգտագործած կտրոնի համար ՀԴՄ-ն կարող է մերժել այդ դաշտով հարցումը
                var prePayment = paid != null ? paid.PrePaymentAmount ?? 0 : 0;
                prePaymentAmountForReturn = prePayment > 0 ? (decimal)prePayment : (decimal?)null;
            }

            var requestObject = new PrintReturnReceiptRequestModel(++Seq, string.IsNullOrEmpty(crn) ? Crn : crn, returnTicketValue, returnItemsList, cashAmountForReturn, cardAmountForReturn, prePaymentAmountForReturn);
            return SendReturnReceiptRequest(requestObject, "PrintReturnReceipt");
        }

        /// <summary>
        /// 4.5.7 Կանխավճարի կտրոնի վերադարձ (պահանջվում է ընթացիկ սեսիա)
        /// Կանխավճարի կտրոնը ապրանքներ չունի. մասնակի վերադարձի գումարները ուղարկվում են
        /// cashAmountForReturn և cardAmountForReturn դաշտերով՝ առանց returnItemList-ի։
        /// </summary>
        /// <param name="returnTicketValue">Վերադարձվող կանխավճարի կտրոնի համար</param>
        /// <param name="cash">Վերադարձվող կանխիկ գումար</param>
        /// <param name="card">Վերադարձվող անկանխիկ գումար</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի դեպքում</returns>
        /// <remarks>cash-ը և card-ը երկուսն էլ null՝ ամբողջական վերադարձ (ուղարկվում է միայն կտրոնի համարը)</remarks>
        public ResponseReceiptModel PrintPrepaymentReturnReceipt(int returnTicketValue, double? cash, double? card, string crn)
        {
            if (!IsConnected)
            {
                return null;
            }

            double? cashAmountForReturn = null, cardAmountForReturn = null;
            if (cash != null || card != null)
            {
                var cashValue = cash ?? 0;
                var cardValue = card ?? 0;
                if (cashValue < 0 || cardValue < 0 || cashValue + cardValue <= 0)
                {
                    Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                    SendError(Response.Code, "PrintPrepaymentReturnReceipt: Վերադարձվող գումարը պետք է լինի դրական, իսկ կանխիկ և անկանխիկ գումարները՝ ոչ բացասական:");
                    return null;
                }
                cashAmountForReturn = cashValue;
                cardAmountForReturn = cardValue;
            }

            var requestObject = new PrintReturnReceiptRequestModel(++Seq, string.IsNullOrEmpty(crn) ? Crn : crn, returnTicketValue, null, cashAmountForReturn, cardAmountForReturn);
            return SendReturnReceiptRequest(requestObject, "PrintPrepaymentReturnReceipt");
        }

        /// <summary>
        /// Վերադարձի կտրոնի հարցման (4.5.7) ուղարկում ՀԴՄ և պատասխանի ստացում
        /// </summary>
        /// <param name="requestObject">Վերադարձի հարցումը</param>
        /// <param name="caller">Կանչող մեթոդի անունը՝ սխալի տեքստի համար</param>
        private ResponseReceiptModel SendReturnReceiptRequest(PrintReturnReceiptRequestModel requestObject, string caller)
        {
            var request = new EcrRequestModel(OP_PRINT_RETURN_RECEIPT, requestObject, SessionKey);
            var requestStream = request.GetRequest();

            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                if (!response.HasResponse)
                {
                    // Միայն եթե ծրագիրը միացրել է լոգը. հարցման մեջ գաղտնաբառ չկա
                    if (EcrLogger.IsEnabled)
                    {
                        OnLog(string.Format("{0}: ՀԴՄ-ն մերժել է, կոդ {1}\nՀարցում: {2}\nՊատասխանի գլխագիր: {3}",
                            caller, (int)Response.Code, request.GetRequestByJson, response.GetResponseString));
                    }
                    SendError(Response.Code, "", request.GetRequestByJson, response.GetResponseString);
                    return null;
                }
                receave = new byte[response.ResponseLength];
                ReceiveAll(receave);
                response.Response = receave;
                var value = response.GetResponse<ResponseReceiptModel>();
                return value;
            }
            catch (Exception ex)
            {
                // Առանց սրա Response-ը կմնար login-ի Ok-ը, և ձախողումը կերևար որպես հաջողություն
                Response = new EcrResponse(ex is SocketException ? EcrResponse.ResponseCodes.NetworkConnectionError : EcrResponse.ResponseCodes.EcrResponceException);
                SendError(Response.Code, caller + ": " + ex.Message);
                return null;
            }
        }

        //public ReturnReceiptResponseModel PrintReturnTicket(string returnTicketValue, string crn, IEcrPaid paid, IEcrTickedAdditonalData ticketData, IEcrReturnItem[] returnItemList)
        //{
        //    if (SessionKey == null) { return null; }
        //    var requestObject = new GetReturnReceiptRequestModel(++Seq, returnTicketValue, crn);
        //    var request = new EcrRequestModel(OP_PRINT_RECEIPT, requestObject, SessionKey);
        //    MessageBox.Show(request.RequestToHex, "", MessageBoxButtons.YesNoCancel);
        //    var requestStream = request.GetRequest();
        //    try
        //    {
        //        Socket.Send(requestStream, requestStream.Length, 0);
        //        var receave = new byte[11];
        //        Socket.Receive(receave);
        //        var response = new EcrResponseModel(receave, SessionKey);
        //        Response = response.ResponseCode;

        //        if (!response.HasResponse)
        //        {
        //            SendError(response.ResponseCode, "", request.GetRequestByJson, response.GetResponseJson.ToString());
        //            return null;
        //        }

        //        if (!response.HasResponse || !getResponse) { return null; }
        //        receave = new byte[response.ResponseLength];
        //        Socket.Receive(receave);
        //        response.Response = receave;
        //        var value = response.GetResponse<ReturnReceiptResponseModel>();
        //        return value;
        //    }
        //    catch (Exception ex)
        //    {
        //        SendException("PrintReturnTicket: " + ex.Message);
        //        return null;
        //    }
        //}

        /// <summary>
        /// 4.6 Սարքի ամսաթվի և ժամի ստացում
        /// պահանջվում է ընթացիկ սեսիա։
        /// Կոդավորումը սեսիայի բանալիով
        /// Հարցում՝
        /// </summary>
        /// <returns></returns>
        public string GetEcrDateTime()
        {
            if (!IsConnected || !IsOperatorLogin) return null;
            var requestObject = new RequestLogoff(++Seq);
            var requestModel = new EcrRequestModel(OP_GET_ECR_DATETIME, requestObject, SessionKey);
            var request = requestModel.GetRequest();
            try
            {
                Socket.Send(request, request.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);

                if (!response.HasResponse)
                {
                    SendError(Response.Code, "", null, response.GetResponseString);
                    return null;
                }
                receave = new byte[response.ResponseLength];
                ReceiveAll(receave);
                response.Response = receave;
                var responce = response.GetResponse<EcrDateTime>();
                return responce != null ? responce.dt : null;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(GetExceptionCode(ex));
                SendError(Response.Code, "Get ECR date time: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// 4.6.1 Կտրոնի ձևանմուշի տպում
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// Հարցում՝
        /// </summary>
        /// <param></param>
        /// <returns></returns>
        public bool PrintBlankTicket()
        {
            var requestObject = new RequestPrintReceiptLatestCopy(++Seq);
            var request = new EcrRequestModel(OP_PRINT_BLANK_TICKET, requestObject, SessionKey);
            var requestStream = request.GetRequest();
            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                return Response.Code == EcrResponse.ResponseCodes.Ok;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "Print blank ticket: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 4.6.3 Կտրոնի էջագլխի եւ էջատակի կարգավորում (պահանջվում է ընթացիկ սեսիա)
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// </summary>
        /// <param name="headers">Էջագլխի տողեր</param>
        /// <param name="footers">Էջատակի տողեր</param>
        /// <returns></returns>
        public bool ConfigureReceiptHeaderFooter(IEnumerable<ReceiptHeader> headers, IEnumerable<ReceiptHeader> footers)
        {
            var validationError = ValidateReceiptLines("headers", headers) ?? ValidateReceiptLines("footers", footers);
            if (validationError != null)
            {
                // Սխալ տողերը ՀԴՄ-ին չեն ուղարկվում
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "ConfigureReceiptHeaderFooter: " + validationError);
                return false;
            }
            var requestObject = new RequestReceiptHeader(++Seq);
            if (headers != null) foreach (var header in headers) requestObject.AddHeader(header);
            if (footers != null) foreach (var footer in footers) requestObject.AddFooter(footer);
            var request = new EcrRequestModel(OP_SETUP_HEADERFOOTER, requestObject, SessionKey);
            var requestStream = request.GetRequest();
            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                if (response.HasResponse)
                {
                    // Մարմինը չի օգտագործվում. ՀԴՄ-ն գործողությունն արդեն հաստատել է գլխագրով, ուստի դրա կորուստը ձախողում չէ
                    TryReceiveResponse(response.ResponseLength);
                }
                return Response.Code == EcrResponse.ResponseCodes.Ok;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "ConfigureReceiptHeaderFooter: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 4.6.4 Կտրոնի էջագլխի Լոգո -ի կարգավորում (պահանջվում է ընթացիկ սեսիա)
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// Նկարը պետք է լինի Bitmap ձևաչափի և չպարունակի 4 բիտից ավել գույներ
        /// </summary>
        /// <param name="bmpBytes">BMP ֆայլի բայթերը</param>
        /// <returns></returns>
        public bool ConfigureReceiptLogo(byte[] bmpBytes)
        {
            if (!IsConnected || !IsOperatorLogin) return false;
            var validationError = ValidateLogo(bmpBytes);
            if (validationError != null)
            {
                // Սխալ ֆայլը ՀԴՄ-ին չի ուղարկվում
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "ConfigureReceiptLogo: " + validationError);
                return false;
            }
            var requestObject = new RequestReceiptHeaderLogo(++Seq, Convert.ToBase64String(bmpBytes));
            var request = new EcrRequestModel(OP_SETUP_HEADERLOGO, requestObject, SessionKey);
            var requestStream = request.GetRequest();
            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                if (response.HasResponse)
                {
                    // Մարմինը չի օգտագործվում. ՀԴՄ-ն գործողությունն արդեն հաստատել է գլխագրով, ուստի դրա կորուստը ձախողում չէ
                    TryReceiveResponse(response.ResponseLength);
                }
                return Response.Code == EcrResponse.ResponseCodes.Ok;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "ConfigureReceiptLogo: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Base64 տեքստի առավելագույն երկարությունը, որ հարցումը տեղավորվի 50 ԿԲ սահմանում
        /// </summary>
        private const int MaxLogoBase64Length = 50000;

        /// <summary>
        /// Ստուգում է էջագլխի/էջատակի տողերը 4.6.3-ի պահանջներով։ Վերադարձնում է սխալի նկարագրությունը կամ null
        /// align: 1-ձախ, 2-կենտրոն, 3-աջ; fsize: 1-5; text-ը պարտադիր է
        /// </summary>
        private static string ValidateReceiptLines(string name, IEnumerable<ReceiptHeader> lines)
        {
            if (lines == null) return null;
            var index = 0;
            foreach (var line in lines)
            {
                if (line == null) return string.Format("{0}[{1}] տողը դատարկ է (null)։", name, index);
                if (!Enum.IsDefined(typeof(ReceiptLineAlign), line.align)) return string.Format("{0}[{1}].align = {2}, թույլատրելի է 1 (ձախ), 2 (կենտրոն), 3 (աջ)։", name, index, line.align);
                if (line.fsize < ReceiptHeader.MinFontSize || line.fsize > ReceiptHeader.MaxFontSize) return string.Format("{0}[{1}].fsize = {2}, թույլատրելի է {3}–{4}։", name, index, line.fsize, ReceiptHeader.MinFontSize, ReceiptHeader.MaxFontSize);
                if (string.IsNullOrWhiteSpace(line.text)) return string.Format("{0}[{1}].text-ը դատարկ է։", name, index);
                index++;
            }
            return null;
        }

        /// <summary>
        /// 4.6.3 հարցման մարմնի JSON-ի կառուցվածքը (seq-ը ստուգման համար պետք չէ)
        /// </summary>
        private class ReceiptHeaderFooterLines
        {
            public List<ReceiptHeader> headers = null;
            public List<ReceiptHeader> footers = null;
        }

        /// <summary>
        /// Socket proxy-ի համար. login-ի պատասխանի մարմնից (գաղտնագրված գաղտնաբառի բանալիով) հանում է սեսիայի բանալին։
        /// Չստացվելու դեպքում վերադարձնում է null։
        /// </summary>
        public static byte[] TryGetSessionKey(byte[] loginResponseBody, byte[] passwordKey)
        {
            try
            {
                var json = Encryption.DecryptString3Des(loginResponseBody, passwordKey);
                if (string.IsNullOrEmpty(json)) return null;
                var session = JsonConvert.DeserializeObject<Session>(json);
                return session != null && !string.IsNullOrEmpty(session.key) ? Convert.FromBase64String(session.key) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Socket proxy-ի համար. ստուգում է 4.6.3 հարցման (սեսիայի բանալիով գաղտնագրված) մարմնի տողերը։
        /// Վերադարձնում է սխալի նկարագրությունը կամ null։ Եթե մարմինը հնարավոր չէ վերծանել կամ կարդալ, վերադարձնում է null,
        /// և հարցումը որոշելու է ՀԴՄ-ը։
        /// </summary>
        public static string ValidateReceiptHeaderFooterRequest(byte[] requestBody, byte[] sessionKey)
        {
            ReceiptHeaderFooterLines lines;
            try
            {
                var json = Encryption.DecryptString3Des(requestBody, sessionKey);
                if (string.IsNullOrEmpty(json)) return null;
                lines = JsonConvert.DeserializeObject<ReceiptHeaderFooterLines>(json);
            }
            catch (Exception)
            {
                return null;
            }
            if (lines == null) return null;
            return ValidateReceiptLines("headers", lines.headers) ?? ValidateReceiptLines("footers", lines.footers);
        }

        /// <summary>
        /// Ստուգում է լոգոյի ֆայլը 4.6.4-ի պահանջներով։ Վերադարձնում է սխալի նկարագրությունը կամ null
        /// </summary>
        private static string ValidateLogo(byte[] bmpBytes)
        {
            // BMP-ի գլխագիրը 54 բայթ է, biBitCount-ը 28-29 բայթերում է
            if (bmpBytes == null || bmpBytes.Length < 54) return "Լոգոյի ֆայլը դատարկ է կամ թերի։";
            if (bmpBytes[0] != (byte)'B' || bmpBytes[1] != (byte)'M') return "Լոգոն պետք է լինի BMP ձևաչափի։";
            var bitCount = bmpBytes[28] | (bmpBytes[29] << 8);
            if (bitCount > 4) return string.Format("Լոգոն պետք է պարունակի առավելագույնը 4 բիտ գույն (16 գույն), այլ ոչ {0} բիտ։", bitCount);
            var base64Length = (bmpBytes.Length + 2) / 3 * 4;
            if (base64Length > MaxLogoBase64Length) return string.Format("Լոգոյի ֆայլը չափազանց մեծ է ({0} բայթ)։ Առավելագույնը՝ {1} բայթ։", bmpBytes.Length, MaxLogoBase64Length / 4 * 3);
            return null;
        }

        /// <summary>
        /// 4.7 ՀԴՄ համաժամանակեցում
        /// Կոդավորումը՝ սեսիայի բանալիով
        /// Հարցում՝
        /// </summary>
        /// <param></param>
        /// <returns></returns>
        public bool SyncEcr()
        {
            var requestObject = new RequestPrintReceiptLatestCopy(++Seq);
            var request = new EcrRequestModel(OP_SYNC_ECR, requestObject, SessionKey);
            var requestStream = request.GetRequest();
            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                return Response.Code == EcrResponse.ResponseCodes.Ok;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "Sync ECR: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// 4.8 ՀԴՄ սարքում առկա վճարային համակարգերի ցանկի ստացում
        /// պահանջվում է ընթացիկ սեսիա։
        /// Կոդավորումը սեսիայի բանալիով
        /// Հարցում՝
        /// </summary>
        /// <returns></returns>
        public PaymentSystemsModel GetPaymentSystemsList()
        {
            var requestObject = new RequestPrintReceiptLatestCopy(++Seq);
            var requestModel = new EcrRequestModel(OP_GET_PAYMENT_Systems_LIST, requestObject, SessionKey);
            var request = requestModel.GetRequest();
            try
            {
                Socket.Send(request, request.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);

                // Ok առանց մարմնի՝ ՀԴՄ-ում վճարային համակարգեր չկան, սա սխալ չէ
                if (response.ResponseCode == EcrResponse.ResponseCodes.Ok && response.ResponseLength == 0)
                {
                    return new PaymentSystemsModel { PaymentSystems = new List<PaymentSystem>() };
                }
                if (!response.HasResponse)
                {
                    SendError(Response.Code, "", requestModel.GetRequestByJson, response.GetResponseString);
                    return null;
                }
                receave = new byte[response.ResponseLength];
                ReceiveAll(receave);
                response.Response = receave;
                var responce = response.GetResponse<PaymentSystemsModel>();
                return responce;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(GetExceptionCode(ex));
                SendError(Response.Code, "GetPaymentSystemsList: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// 4.9 Մեկ eMark կոդի ստուգում
        /// պահանջվում է ընթացիկ սեսիա։
        /// Կոդավորումը սեսիայի բանալիով
        /// Հարցում՝
        /// </summary>
        /// <returns></returns>
        public bool CheckEmark(string emark)
        {
            if (!IsConnected || !IsOperatorLogin) return false;
            var validationError = ValidateEmark(emark);
            if (validationError != null)
            {
                // Սխալ կոդը ՀԴՄ-ին չի ուղարկվում
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "CheckEmark: " + validationError);
                return false;
            }
            var requestObject = new RequestCheckEmark(++Seq, emark);
            var requestModel = new EcrRequestModel(OP_CHECK_EMARK, requestObject, SessionKey);
            var request = requestModel.GetRequest();
            try
            {
                Socket.Send(request, request.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new EcrResponse(response.ResponseCode);
                if (response.HasResponse)
                {
                    // Մարմինը չի օգտագործվում. ՀԴՄ-ն գործողությունն արդեն հաստատել է գլխագրով, ուստի դրա կորուստը ձախողում չէ
                    TryReceiveResponse(response.ResponseLength);
                }
                return Response.Code == EcrResponse.ResponseCodes.Ok;
            }
            catch (Exception ex)
            {
                Response = new EcrResponse(GetExceptionCode(ex));
                SendError(Response.Code, "CheckEmark: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Ստուգում է eMark կոդը 4.9-ի պահանջներով։ Վերադարձնում է սխալի նկարագրությունը կամ null
        /// </summary>
        private static string ValidateEmark(string emark)
        {
            if (string.IsNullOrEmpty(emark)) return "eMark կոդը դատարկ է։";
            if (emark.Length < 29 || emark.Length > 110)
                return string.Format("eMark կոդը պետք է լինի 29-ից 110 նիշ, այլ ոչ {0}։", emark.Length);
            foreach (var c in emark)
            {
                // Թույլատրված են ASCII 33-126 և ASCII 29 (GS)
                if ((c < 33 || c > 126) && c != 29)
                    return string.Format("eMark կոդը պարունակում է անթույլատրելի նիշ (կոդ {0})։", (int)c);
            }
            return null;
        }

        #endregion
    }
}
