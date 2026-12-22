using System;
using CashReg.Interfaces;
using CashReg.Models;

namespace CashReg.Managers
{
    /// <summary>
    /// 4.5.8 Կանխիկի մուտքի և ելքի մենեջեր
    /// </summary>
    public class CashManager : RequestsManager
    {

        #region Constructors
        /// <summary>
        /// Ստեղծում է մենեջերը և անմիջապես կատարում օպերատորի մուտք
        /// </summary>
        /// <param name="settings">ՀԴՄ կարգավորումներ</param>
        /// <param name="errorCallBack">Callback ՀԴՄ սխալների համար</param>
        /// <param name="exceptionCallBack">Callback ներքին սխալների համար</param>
        public CashManager(IEcrSettings settings, Action<string> errorCallBack, Action<string> exceptionCallBack) : base(settings, errorCallBack, exceptionCallBack)
        {
            OperatorLogin();
        }
        #endregion

        #region External methods
        /// <summary>
        /// 4.5.8 Կանխիկի մուտք, կանխիկի ելք
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="isCashIn"></param>
        /// <param name="description"></param>
        /// <returns></returns>
        public bool SetCash(double amount, bool isCashIn, string description)
        {
            if (!IsConnected)
            {
                // Կապի ձախողումը այլ տեղ չի հաղորդվում (Response-ը դրված է Connect-ում)
                SendError(Response.Code, string.Format("SetCash: ՀԴՄ-ի հետ կապ չկա: IsCashIn:{0}", isCashIn));
                return false;
            }
            // Օպերատորի մուտքի սխալն արդեն հաղորդվել է TryGetOperatorLogin-ում
            if (!IsOperatorLogin) { return false; }
            var requestObject = new CashModel(++Seq, amount, isCashIn, _ecrCashier.Cashier, description);
            var request = new EcrRequestModel(OP_GET_CASH_RECEIPT_WITHDRAWAL, requestObject, SessionKey);
            var requestStream = request.GetRequest();
            try
            {
                Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                ReceiveAll(receave);
                var response = new EcrResponseModel(receave, SessionKey);
                Response = new Helper.EcrResponse(response.ResponseCode);
                if (response.HasResponse)
                {
                    // Մարմինը չի օգտագործվում. ՀԴՄ-ն գործողությունն արդեն հաստատել է գլխագրով, ուստի դրա կորուստը ձախողում չէ
                    TryReceiveResponse(response.ResponseLength);
                }
                return Response.Code == Helper.EcrResponse.ResponseCodes.Ok;
            }
            catch (Exception ex)
            {
                Response = new Helper.EcrResponse(Helper.EcrResponse.ResponseCodes.EcrRequestException);
                SendException(string.Format("Set Cash exception: IsCashIn:{0} error:{1}", isCashIn, ex.Message));
                return false;
            }
        }
        #endregion

    }
}
