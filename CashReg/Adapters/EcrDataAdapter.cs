using CashReg.Helper;
using CashReg.Interfaces;
using System;

namespace CashReg.Adapters
{
    /// <summary>
    /// ՀԴՄ-ից տվյալների ստացման ադապտեր (օպերատորներ, բաժիններ, վճարային համակարգեր և այլն)
    /// </summary>
    public class EcrDataAdapter : EcrAdapterBase
    {

        /// <summary>
        /// Ստեղծում է տվյալների ստացման ադապտերը և դրա RequestsManager-ը
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="messageCallback">Հաղորդագրությունների callback</param>
        /// <param name="exceptionCallback">Սխալների callback</param>
        public EcrDataAdapter(IEcrSettings ecrSettings, Action<string> messageCallback, Action<Exception> exceptionCallback) : base(ecrSettings, messageCallback, exceptionCallback) { }

        /// <summary>
        /// 4.5.1 ՀԴՄ օպերատորների և բաժինների ստացում
        /// </summary>
        /// <returns></returns>
        public UsersAndDepartments GetUsersDepsList()
        {
            Manager.Connect();
            UsersAndDepartments operatorsAndDeps = Manager.IsConnected ? Manager.GetOperatorsAndDeps() : null;
            Result = Manager.Response;
            Manager.Dispose();

            return operatorsAndDeps;
        }

        /// <summary>
        /// 4.6 Սարքի ամսաթվի և ժամի ստացում
        /// </summary>
        /// <returns></returns>
        public string GetEcrDateTime()
        {
            string dateTime = null;
            try
            {
                if (Manager.OperatorLogin())
                {
                    dateTime = Manager.GetEcrDateTime();
                }
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return dateTime;
        }

        /// <summary>
        /// 4.8 ՀԴՄ սարքում առկա վճարային համակարգերի ցանկի ստացում
        /// (պահանջվում է ընթացիկ սեսիա)։
        /// </summary>
        /// <returns></returns>
        public PaymentSystemsModel GetPaymentSystems()
        {
            PaymentSystemsModel paymentSystems = null;
            try
            {
                if (Manager.OperatorLogin())
                {
                    paymentSystems = Manager.IsConnected ? Manager.GetPaymentSystemsList() : null;
                }
            }
            catch (Exception ex)
            {
                throw new Exception(string.Format("Data adapter (Payment systems): {0}", ex.Message));
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return paymentSystems;
        }

        /// <summary>
        /// 4.9 Մեկ eMark կոդի ստուգում
        /// (պահանջվում է ընթացիկ սեսիա)։
        /// </summary>
        /// <param name="emark"></param>
        /// <returns></returns>
        public bool CheckEmark(string emark)
        {
            bool pr = false;
            try
            {
                if (Manager.OperatorLogin())
                {
                    pr = Manager.CheckEmark(emark);
                }
            }
            finally
            {
                Result = Manager.Response;
                Manager.Dispose();
            }
            return pr;
        }
    }
}
