using CashReg.Helper;
using CashReg.Models;
using System;

namespace CashReg.Managers
{
    /// <summary>
    /// 4.6.2 ՀԴՄ հաշվետվության (X, Z) տպում՝ արդեն մուտք գործած RequestsManager-ի միջոցով
    /// </summary>
    public class EcrReportManager
    {
        #region Internal properies
        private ReportType _reportType;
        private long _startDate;
        private long _endDate;
        private RequestsManager _manager;
        #endregion //Internal proerpties

        #region Constructors
        /// <summary>
        /// Ստեղծում է հաշվետվության մենեջերը
        /// </summary>
        /// <param name="reportType">Հաշվետվության տեսակը</param>
        /// <param name="startDate">Սկիզբը (Unix ժամանակ)</param>
        /// <param name="endDate">Ավարտը (Unix ժամանակ)</param>
        /// <param name="manager">Մենեջերը, որով օպերատորը մուտք է գործել</param>
        public EcrReportManager(ReportType reportType, long startDate, long endDate, RequestsManager manager)
        {
            _reportType = reportType;
            _startDate = startDate;
            _endDate = endDate;
            _manager = manager;
            //base.OperatorLogin();
        }
        #endregion //Constructors

        #region External methods
        /// <summary>
        /// Ուղարկում է հաշվետվության հարցումը և արդյունքը գրում մենեջերի Response-ում։ Սխալի դեպքում հաղորդում է մենեջերի SendError-ով
        /// </summary>
        /// <returns>false, եթե օպերատորը մուտք չի գործել կամ ուղարկումը ձախողվել է</returns>
        public bool GetReport()
        {
            if (_manager==null || !_manager.IsOperatorLogin) {return false;}
            var requestStream = GetRequestStream();
            try
            {
                _manager.Socket.Send(requestStream, requestStream.Length, 0);
                var receave = new byte[11];
                _manager.ReceiveAll(receave);
                var response = new EcrResponseModel(receave, _manager.PasswordKey);
                _manager.Response = new EcrResponse(response.ResponseCode);
                return true;
            }
            catch (Exception ex)
            {
                _manager.Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                _manager.SendError(_manager.Response.Code, "GetReport: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Կազմում է հաշվետվության հարցումը (seq-ը մեծացնելով), կոդավորված սեսիայի բանալիով
        /// </summary>
        /// <returns>Հարցման բայթերը</returns>
        public byte[] GetRequestStream()
        {
            var requestObject = new EcrReportRequestModel(++_manager.Seq, _reportType, _startDate, _endDate);
            var request = new EcrRequestModel(ManagerBase.OP_PRINT_REPORT, requestObject, _manager.SessionKey);
            return request.GetRequest();
        }
        #endregion
       
    }
}
