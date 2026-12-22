using CashReg.Helper;
using CashReg.Interfaces;
using System;

namespace CashReg.Adapters
{
    /// <summary>
    /// ՀԴՄ-ի հետ կապի ստուգման ադապտեր
    /// </summary>
    public class EcrConnectionAdapter : EcrAdapterBase
    {
        /// <summary>
        /// Ստեղծում է կապի ստուգման ադապտերը և դրա RequestsManager-ը
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="messageCallback">Հաղորդագրությունների callback</param>
        /// <param name="exceptionCallback">Սխալների callback</param>
        public EcrConnectionAdapter(IEcrSettings ecrSettings, Action<string> messageCallback, Action<Exception> exceptionCallback) : base(ecrSettings, messageCallback, exceptionCallback) { }


        /// <summary>
        /// Կապի ստուգում
        /// </summary>
        /// <returns></returns>
        public bool TryConnection()
        {
            var isConnected = Manager.Connect();
            Manager.Disconnect();
            return isConnected;
        }

        /// <summary>
        /// ECR ծառայության (սերվերի) և դրա միջոցով ՀԴՄ-ի կապի ստուգում՝ կարգավորումների Ip:Port-ով։
        /// Կանչել միայն այն դեպքում, երբ Ip:Port-ը ծառայության հասցեն է. ուղիղ ՀԴՄ-ի համար՝ TryConnection։
        /// </summary>
        /// <returns>true, եթե ծառայությունը հասանելի է, և ՀԴՄ-ն կապի մեջ է</returns>
        public bool TryEcrConnection()
        {
            if (Manager == null)
            {
                Result = new EcrResponse(EcrResponse.ResponseCodes.EcrSettingsError);
                OnMessage("ECR ծառայության կարգավորումները թերի են:");
                return false;
            }
            try
            {
                if (!Manager.Connect())
                {
                    Result = Manager.Response;
                    OnMessage(Result.Code == EcrResponse.ResponseCodes.EcrSettingsError
                        ? "ECR ծառայության կարգավորումները թերի են:"
                        : "ECR ծառայությունը հասանելի չէ:");
                    return false;
                }
                Manager.TryCheckEcrConnection();
                Result = Manager.Response;
                switch (Result.Code)
                {
                    case EcrResponse.ResponseCodes.Ok:
                        OnMessage("ECR ծառայությունը միացված է, ՀԴՄ-ն կապի մեջ է:");
                        return true;
                    case EcrResponse.ResponseCodes.NetworkConnectionError:
                        OnMessage("ECR ծառայությունը միացված է, ՀԴՄ-ն կապի մեջ չէ:");
                        return false;
                    default:
                        OnMessage(string.Format("ECR ծառայությունը միացված է, ՀԴՄ-ի կապի ստուգումը ձախողվել է: {0} ({1})", Result.Description, (int)Result.Code));
                        return false;
                }
            }
            finally
            {
                Manager.Dispose();
            }
        }
    }
}
