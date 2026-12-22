using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using CashReg.Helper;
using CashReg.Interfaces;

namespace CashReg.Managers
{
    /// <summary>
    /// ՀԴՄ-ի հետ TCP կապի բազային դաս. կապ, բանալիներ, հարցումների հերթական համար և սխալների հաղորդում
    /// </summary>
    public class ManagerBase : IDisposable
    {
        /// <summary>
        /// ՀԴՄ սխալի հաղորդագրության մշակիչ
        /// </summary>
        /// <param name="message">Սխալի տեքստը</param>
        public delegate void OnErrorMessage(string message);
        /// <summary>
        /// Կանչվում է ՀԴՄ սխալի դեպքում (SendError)
        /// </summary>
        public event OnErrorMessage OnErrorReceived;

        /// <summary>
        /// Ներքին սխալի (exception) հաղորդագրության մշակիչ
        /// </summary>
        /// <param name="message">Սխալի տեքստը</param>
        public delegate void OnExceptionDelegate(string message);
        /// <summary>
        /// Կանչվում է ներքին սխալի (exception) դեպքում (SendException)
        /// </summary>
        public event OnExceptionDelegate OnException;
        #region Internal properties
        private int _timeout = 60000;
        private int _bufferSize = 16384;
        private string _password;
        private byte[] _passwordKey = new byte[24];
        private int _seq = 1;
        private EcrResponse _response = new EcrResponse(EcrResponse.ResponseCodes.UNKNOWN_RESPONSE_CODE);
        #endregion

        #region Constants

        /// <summary>
        /// ECR.Services-ի ներքին կոդ. ՀԴՄ-ի հետ կապի ստուգում (202)
        /// </summary>
        public const byte CheckEcrConnection = (byte)EcrExecuiteActions.CheckEcrConnection;
        /// <summary>
        /// Դատարկ կոդ (0)
        /// </summary>
        public const byte ZERO = 0;

        /// <summary>
        /// 1. ՀԴՄ օպերատորների և բաժինների ցանկի ստացում
        /// </summary>
        public const byte OP_LIST_OPS_AND_DEPS = 1;
        /// <summary>
        /// 2. Օպերատորի մուտք (սեսիայի հաստատում)
        /// </summary>
        public const byte OP_OPS_LOGIN = 2;
        /// <summary>
        /// 3. Օպերատորի ելք. ՀԴՄ-ն պատասխան չի ուղարկում
        /// </summary>
        public const byte OP_OPS_LOGOUT = 3;
        /// <summary>
        /// 4. Կտրոնի տպում (4.5.4)
        /// </summary>
        public const byte OP_PRINT_RECEIPT = 4;
        /// <summary>
        /// 5. Վերջին կտրոնի կրկնօրինակի տպում
        /// </summary>
        public const byte OP_PRINT_LAST_RECEIPT = 5;
        /// <summary>
        /// 6. Վերադարձի կտրոնի տպում (4.5.7)
        /// </summary>
        public const byte OP_PRINT_RETURN_RECEIPT = 6;
        /// <summary>
        /// 7. Կտրոնի էջագլխի և էջատակի կարգավորում
        /// </summary>
        public const byte OP_SETUP_HEADERFOOTER = 7;
        /// <summary>
        /// 8. Կտրոնի էջագլխի լոգոյի կարգավորում
        /// </summary>
        public const byte OP_SETUP_HEADERLOGO = 8;
        /// <summary>
        /// 9. X կամ Z հաշվետվության տպում
        /// </summary>
        public const byte OP_PRINT_REPORT = 9;
        /// <summary>
        /// 10. Կտրոնի տվյալների ստացում (4.5.6)
        /// </summary>
        public const byte OP_GET_RECEIPT_DATA = 10;
        /// <summary>
        /// 11. Կանխիկի մուտք կամ ելք
        /// </summary>
        public const byte OP_GET_CASH_RECEIPT_WITHDRAWAL = 11;
        /// <summary>
        /// 12. Սարքի ամսաթվի և ժամի ստացում
        /// </summary>
        public const byte OP_GET_ECR_DATETIME = 12;
        /// <summary>
        /// 13. Կտրոնի ձևանմուշի տպում
        /// </summary>
        public const byte OP_PRINT_BLANK_TICKET = 13;
        /// <summary>
        /// 14. ՀԴՄ սարքի համաժամանակեցում
        /// </summary>
        public const byte OP_SYNC_ECR = 14;
        /// <summary>
        /// 15. Վճարային համակարգերի ցանկի ստացում
        /// </summary>
        public const byte OP_GET_PAYMENT_Systems_LIST = 15;
        /// <summary>
        /// 16. eMark կոդի ստուգում
        /// </summary>
        public const byte OP_CHECK_EMARK = 16;

        #endregion //Constants

        #region Internal properties
        /// <summary>
        /// Կանչողի callback-ը ՀԴՄ սխալների համար
        /// </summary>
        protected Action<string> ErrorCallBack;
        /// <summary>
        /// Կանչողի callback-ը ներքին սխալների (exception) համար
        /// </summary>
        protected Action<string> ExceptionCallBack;

        /// <summary>
        /// ՀԴՄ-ի հետ բաց TCP socket-ը կամ null
        /// </summary>
        public Socket Socket { get; private set; }
        /// <summary>
        /// ՀԴՄ-ի IP հասցեն
        /// </summary>
        protected string Ip { get; private set; }
        /// <summary>
        /// ՀԴՄ-ի TCP պորտը
        /// </summary>
        protected int Port { get; private set; }
        /// <summary>
        /// ՀԴՄ-ի գրանցման համարը
        /// </summary>
        protected string Crn { get; private set; }
        /// <summary>
        /// Socket-ի ուղարկման և ստացման սպասման ժամանակը, մվ (լռելյայն՝ 60000)
        /// </summary>
        protected int Timeout { get { return _timeout; } private set { _timeout = value; } }
        /// <summary>
        /// Socket-ի բուֆերի չափը, բայթ (լռելյայն՝ 16384)
        /// </summary>
        protected int BufferSize { get { return _bufferSize; } private set { _bufferSize = value; } }
        /// <summary>
        /// Գաղտնաբառից կազմված 24 բայթանոց 3DES բանալին (օպերատորի մուտքի և ցանկի հարցումների համար)
        /// </summary>
        public byte[] PasswordKey { get { return _passwordKey; } private set { _passwordKey = value; } }
        /// <summary>
        /// Սեսիայի 3DES բանալին, ստացվում է օպերատորի մուտքից հետո
        /// </summary>
        public byte[] SessionKey { get; protected set; }
        /// <summary>
        /// Հարցման հերթական համարը (seq)
        /// </summary>
        public int Seq { get { return _seq; } set { _seq = value; } }
        /// <summary>
        /// ՀԴՄ-ի հետ կապի գաղտնաբառը. փոխելիս վերահաշվարկվում է PasswordKey-ը
        /// </summary>
        protected string Password
        {
            get { return _password; }
            set
            {
                _password = value;
                _passwordKey = Encryption.GetSHA256Hash(value);
            }
        }
        #endregion

        #region External properties
        /// <summary>
        /// true, եթե TCP կապը ՀԴՄ-ի հետ բաց է
        /// </summary>
        public bool IsConnected { get; private set; }
        /// <summary>
        /// Վերջին գործողության արդյունքը
        /// </summary>
        public EcrResponse Response { get { return _response; } set { _response = value; } }

        /// <summary>
        /// Կազմում է ՀԴՄ սխալի հաղորդագրությունը և ուղարկում OnErrorReceived-ին և ErrorCallBack-ին։ Անհայտ կոդի դեպքում ավելացնում է հարցումը և պատասխանը
        /// </summary>
        /// <param name="errorCode">Սխալի կոդը</param>
        /// <param name="errorMessage">Լրացուցիչ տեքստ</param>
        /// <param name="request">Հարցումը (անհայտ սխալի դեպքում)</param>
        /// <param name="responce">Պատասխանը (անհայտ սխալի դեպքում)</param>
        protected internal void SendError(EcrResponse.ResponseCodes errorCode, string errorMessage, string request = null, string responce = null)
        {
            var message = string.Format("ՀԴՄ սխալ\nԿոդ: {0}\nՍխալ: {1}\n{2}", (int)errorCode, EcrResponse.GetExceptionDescription(errorCode), errorMessage);
            if ((request != null || responce != null) && (errorCode == EcrResponse.ResponseCodes.UNKNOWN_RESPONSE_CODE || errorCode == EcrResponse.ResponseCodes.UnknownError))
                message = string.Format("{0}\nՍխալ: {1}\nՀարցում: {2}\nՊատասխան: {3}", message, errorMessage, request, responce);

            var handler = OnErrorReceived;
            if (handler != null) handler(message);
            if (ErrorCallBack != null) ErrorCallBack(message);
        }
        /// <summary>
        /// Ուղարկում է ներքին սխալը OnException-ին, EcrLogger-ին (եթե միացված է) և ExceptionCallBack-ին
        /// </summary>
        /// <param name="message">Սխալի տեքստը</param>
        /// <param name="title">Չի օգտագործվում</param>
        protected void SendException(string message, string title = null)
        {
            var handler = OnException;
            if (handler != null)
            {
                handler(message);
            }
            OnLog(message);
            if (ExceptionCallBack != null) ExceptionCallBack(message);
        }
        /// <summary>
        /// Գրում է հաղորդագրությունը EcrLogger-ում (եթե լոգը միացված է)
        /// </summary>
        /// <param name="message">Հաղորդագրությունը</param>
        public static void OnLog(string message)
        {
            EcrLogger.Log(message);
        }
        #endregion

        #region Constructors
        /// <summary>
        /// Դատարկ մենեջեր՝ առանց կարգավորումների
        /// </summary>
        protected ManagerBase()
        {

        }
        /// <summary>
        /// Ստեղծում է մենեջերը ՀԴՄ-ի կարգավորումներով։ Callback-ները պահվում են միշտ, իսկ ecrSettings-ը null-ի դեպքում կարգավորումները չեն լրացվում
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ-ի IP, պորտ, գաղտնաբառ և գրանցման համար</param>
        /// <param name="errorCallBack">Callback ՀԴՄ սխալների համար</param>
        /// <param name="exceptionCallBack">Callback ներքին սխալների համար</param>
        protected ManagerBase(IEcrSettings ecrSettings, Action<string> errorCallBack, Action<string> exceptionCallBack)
        {
            ErrorCallBack = errorCallBack;
            ExceptionCallBack = exceptionCallBack;

            if (ecrSettings == null) { return; }
            Ip = ecrSettings.Ip;
            Port = ecrSettings.Port;
            Password = ecrSettings.Password;
            Crn = ecrSettings.Crn;
        }
        #endregion //Constructors

        #region Internal methods
        /// <summary>
        /// Socket connetion
        /// </summary>
        /// <param name="server"></param>
        /// <param name="port"></param>
        /// <returns></returns>
        private bool SocketConnect(string server, int port)
        {
            try
            {
                IPAddress ipAddress = IPAddress.Parse(server);
                IPEndPoint ipe = new IPEndPoint(ipAddress, port);
                var socket = new Socket(ipe.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                socket.ReceiveTimeout = socket.SendTimeout = Timeout;
                socket.ReceiveBufferSize = socket.SendBufferSize = BufferSize;
                socket.Connect(ipe);
                Socket = socket.Connected ? socket : null;
                return socket.Connected;
            }
            catch (Exception)
            {
                return false;
            }
        }
        /// <summary>
        /// Պահում է սեսիայի բանալին
        /// </summary>
        /// <param name="sessionKey">Սեսիայի բանալին</param>
        protected void SetSessionKey(byte[] sessionKey)
        {
            SessionKey = sessionKey;
        }
        /// <summary>
        /// Բացում է TCP կապը ՀԴՄ-ի հետ (եթե արդեն բաց չէ) և Response-ում գրում Ok կամ NetworkConnectionError։
        /// Եթե IP հասցեն կարգավորված չէ, չի միանում և գրում է EcrSettingsError
        /// </summary>
        /// <returns>true, եթե կապը բաց է</returns>
        public bool Connect()
        {
            try
            {
                if (IsConnected) return true;
                if (string.IsNullOrWhiteSpace(Ip))
                {
                    // ՀԴՄ-ն կարգավորված չէ. միանալու փորձը կտար «Կապի խնդիր», իսկ իրական պատճառը կարգավորումներն են
                    Response = new EcrResponse(EcrResponse.ResponseCodes.EcrSettingsError);
                    return false;
                }
                IsConnected = SocketConnect(Ip, Port);
                Response = new EcrResponse(IsConnected ? EcrResponse.ResponseCodes.Ok : EcrResponse.ResponseCodes.NetworkConnectionError);
                return IsConnected;
            }
            catch (Exception ex)
            {
                // SendException-ը ստուգում է event-ը null-ի համար և սխալն ուղարկում է callback-ով
                Response = new EcrResponse(EcrResponse.ResponseCodes.NetworkConnectionError);
                SendException("Connect: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Close connections and disconnect.
        /// </summary>
        public void Disconnect()
        {
            try
            {
                if (IsConnected && Socket != null)
                {
                    if (Socket.Connected)
                        Socket.Disconnect(false);

                    Socket.Close();
                    IsConnected = false;
                }
            }
            catch (Exception)
            {
                return;
            }
            finally
            {
                Socket = null;
                IsConnected = false;
            }

        }

        /// <summary>
        /// Socket-ից կարդում է ճիշտ buffer.Length բայթ։ TCP-ն պատասխանը կարող է ուղարկել մի քանի մասով։
        /// Եթե մյուս կողմը փակում է կապը մինչև բոլոր բայթերի ստացումը, նետում է SocketException (ConnectionReset),
        /// ինչպես կապի ընդհատման դեպքում։
        /// </summary>
        /// <param name="buffer">Լրացվող բուֆերը</param>
        public void ReceiveAll(byte[] buffer)
        {
            var received = 0;
            while (received < buffer.Length)
            {
                var read = Socket.Receive(buffer, received, buffer.Length - received, SocketFlags.None);
                if (read == 0) throw new SocketException((int)SocketError.ConnectionReset);
                received += read;
            }
        }
        #endregion

        #region External methods

        /// <summary>
        /// Disconnect.
        /// </summary>
        public virtual void Dispose()
        {
            Disconnect();
        }
        #endregion //External methosd
    }
}

