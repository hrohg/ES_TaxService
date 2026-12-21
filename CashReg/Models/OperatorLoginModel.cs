using CashReg.Helper;
using CashReg.Interfaces;

namespace CashReg.Models
{
    /// <summary>
    /// 4.5.2 Օպերատորի մուտքի հարցման և պատասխանի մոդելներ
    /// </summary>
    public class OperatorLoginModel
    {
        /// <summary>
        /// Օպերատորի մուտքի հարցումը (կոդավորվում է գաղտնաբառի բանալիով)
        /// </summary>
        public class RequestOperatorLogin
        {
            #region Internal fields
            private string _password;
            private int _cashier;
            private string _pin;
            #endregion

            #region External properties
            /// <summary>
            /// ՀԴՄ-ի հետ կապի գաղտնաբառը
            /// </summary>
            public string password { get { return _password; } set { _password = value; } }
            /// <summary>
            /// Գանձապահի (օպերատորի) համարը
            /// </summary>
            public int cashier { get { return _cashier; } set { _cashier = value; } }
            /// <summary>
            /// Գանձապահի PIN կոդը
            /// </summary>
            public string pin { get { return _pin; } set { _pin = value; } }
            #endregion

            #region Constructors
            /// <summary>
            /// Ստեղծում է մուտքի հարցումը
            /// </summary>
            /// <param name="ecrCashier">Գանձապահի համարը և PIN-ը կամ null</param>
            /// <param name="pass">ՀԴՄ-ի հետ կապի գաղտնաբառը</param>
            public RequestOperatorLogin(IEcrCashier ecrCashier, string pass)
            {
                if (ecrCashier != null)
                {
                    cashier = ecrCashier.Cashier;
                    pin = ecrCashier.Pin;
                }
                password = pass;
            }
            #endregion
        }

        /// <summary>
        /// Օպերատորի մուտքի պատասխանը
        /// </summary>
        public class ResponseOperatorLogin
        {
            #region Internal fields
            private string _key;
            #endregion

            #region External fields
            /// <summary>
            /// Պատասխանի կոդը
            /// </summary>
            public int ResponseCode { get; set; }
            /// <summary>
            /// Սեսիայի բանալին Base64 տեսքով
            /// </summary>
            public string Key { get { return _key; } set { _key = value; } }
            #endregion

            #region External methods
            /// <summary>
            /// Սեսիայի բանալին բայթերով (Key-ը Base64-ից վերծանված)
            /// </summary>
            public byte[] GetKeyBytes()
            {
                return System.Convert.FromBase64String(_key);
            }
            #endregion
        }

        /// <summary>
        /// Օպերատորի մուտքի տվյալներ (գաղտնաբառ, գանձապահ, PIN)
        /// </summary>
        public class RequestLogin
        {
            private readonly string _password;
            private readonly EcrCashier _cashier;
            /// <summary>
            /// ՀԴՄ-ի հետ կապի գաղտնաբառը
            /// </summary>
            public string Password { get { return _password; } }
            /// <summary>
            /// Գանձապահի (օպերատորի) համարը
            /// </summary>
            public int Cashier { get { return _cashier.Cashier; } }
            /// <summary>
            /// Գանձապահի PIN կոդը
            /// </summary>
            public string Pin { get { return _cashier.Pin; } }

            /// <summary>
            /// Ստեղծում է մուտքի տվյալները
            /// </summary>
            /// <param name="ecrCasier">Գանձապահը, null՝ դատարկ գանձապահ</param>
            /// <param name="password">ՀԴՄ-ի հետ կապի գաղտնաբառը</param>
            public RequestLogin(EcrCashier ecrCasier, string password)
            {
                _cashier = ecrCasier ?? new EcrCashier();
                _password = password;
            }
        }
    }
}
