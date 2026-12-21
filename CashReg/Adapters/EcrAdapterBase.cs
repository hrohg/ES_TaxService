using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Managers;
using System;

namespace CashReg.Adapters
{
    /// <summary>
    /// Ecr Server Base
    /// </summary>
    //[ComVisible(true)]
    public class EcrAdapterBase : IEcrPrintTicketAdapter, IDisposable
    {
        #region Evens      
        /// <summary>
        /// On Error Method
        /// </summary>
        /// <param name="ex"></param>
        public delegate void OnErrorDelegate(Exception ex);
        /// <summary>
        /// On Error event
        /// </summary>
        public virtual event OnErrorDelegate OnErrorEvent;
        #endregion Events

        #region Internal properties       
        /// <summary>
        /// Author detail
        /// </summary>
        protected const string _version = "FV26.1209.216.073";
        /// <summary>
        /// Գրադարանի մասին տեքստը
        /// </summary>
        protected const string _aboutVersion = "This is free version of the Electric Cash Register. All rights reserved.";
        /// <summary>
        /// Հեղինակը
        /// </summary>
        protected const string _author = "Hrayr Gishyan";
        /// <summary>
        /// Հեղինակի կոնտակտները
        /// </summary>
        protected const string _authorContacts = "e-mail:HrayrGishyan@gmail.com \n Moble:+374 94 88 19 83";

        /// <summary>
        /// Error code detail
        /// </summary>
        protected IEcrSettings EcrSettings;
        /// <summary>
        /// Կանչողի callback-ը տեղեկատվական հաղորդագրությունների համար
        /// </summary>
        protected Action<string> MessageCallback;
        /// <summary>
        /// Կանչողի callback-ը սխալների համար (TaxServiceException)
        /// </summary>
        protected Action<Exception> ErrorCallback;
        /// <summary>
        /// Սխալի կոդը (ադապտերներում չի լրացվում)
        /// </summary>
        protected EcrResponse.ResponseCodes ErrorCode;
        /// <summary>
        /// ՀԴՄ-ին հարցումներ ուղարկող մենեջերը (ստեղծվում է GetRequestsManager-ով)
        /// </summary>
        protected RequestsManager Manager;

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
        /// <summary>
        /// Վերջին գործողության արդյունքը (մենեջերի Response-ը)
        /// </summary>
        public EcrResponse Result { get; protected set; }
        #endregion

        #region Contructors
        /// <summary>
        /// 
        /// </summary>
        /// <param></param>
        protected EcrAdapterBase(IEcrSettings ecrSettings, Action<string> messageCallback, Action<Exception> exceptionCallback)
        {
            EcrSettings = ecrSettings;
            MessageCallback = messageCallback;
            ErrorCallback = exceptionCallback;
            Initialize();
        }
        #endregion Constructors

        #region Internal methods
        /// <summary>
        /// Ստեղծում է մենեջերը EcrSettings-ով (CreateConnection)
        /// </summary>
        protected void Initialize()
        {
            CreateConnection(EcrSettings);
            if (Manager == null) return;
            //Manager.OnErrorReceived += OnErrorReceived;
            //Manager.OnException += OnException;
        }

        /// <summary>
        /// Ստեղծում է մենեջերը։ Ժառանգը կարող է վերադարձնել ընդլայնված մենեջեր (օր.՝ ReturnReceiptManager)։
        /// Կանչվում է կոնստրուկտորից, ուստի override-ը պետք է օգտագործի միայն բազային դասի դաշտերը։
        /// </summary>
        protected virtual RequestsManager GetRequestsManager(IEcrSettings ecrSettings)
        {
            return new RequestsManager(ecrSettings, MessageCallback, OnException);
        }

        /// <summary>
        /// Ուղարկում է հաղորդագրությունը MessageCallback-ին
        /// </summary>
        /// <param name="message">Հաղորդագրությունը</param>
        protected virtual void OnMessage(string message)
        {
            if (MessageCallback != null) MessageCallback(message);
        }

        /// <summary>
        /// Սխալը փաթեթավորում է TaxServiceException-ի մեջ և ուղարկում OnErrorEvent-ին և ErrorCallback-ին։ Դատարկ հաղորդագրության դեպքում վերցնում է Result-ի նկարագրությունը
        /// </summary>
        /// <param name="message">Սխալի տեքստը կամ դատարկ</param>
        protected virtual void OnErrorReceived(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                message = string.Format("{0} ({1}) ", Result.Description, Result.Code);
            }

            Exception ex = new TaxServiceException(message);
            try
            {
                var handler = OnErrorEvent;
                if (handler != null) handler(ex);

                //if (Manager != null) Manager.Dispose();
            }
            catch (Exception e)
            {
                var handler = OnErrorEvent;
                if (handler != null) handler(ex);
                message = ex.Message;
            }
            finally
            {
                if (ErrorCallback != null) ErrorCallback(ex);
            }
        }

        /// <summary>
        /// Ներքին սխալ. գրում է EcrResponse.OnException-ով (լոգ) և փակում մենեջերի կապը
        /// </summary>
        /// <param name="message">Սխալի տեքստը</param>
        protected virtual void OnException(string message)
        {
            EcrResponse.OnException(message);
            Manager.Dispose();
        }

        #endregion Internal methods        

        #region Connections
        /// <summary>
        /// Initializing server and connecting
        /// </summary>
        /// <param name="settings"></param>
        /// <returns></returns>
        public bool CreateConnection(IEcrSettings settings)
        {
            if (settings == null) return false;
            EcrSettings = settings;
            Manager = GetRequestsManager(settings);
            return (Manager != null);
        }

        /// <summary>
        /// ՀԴՄ օպերատորորի մուտք
        /// </summary>
        /// <returns></returns>
        public bool TryOperatorLogin()
        {
            var isOperatorLogin = Manager.TryOperatorLogin();
            Result = Manager.Response;
            Manager.Dispose();
            return isOperatorLogin;
        }

        /// <summary>
        /// ՀԴՄ օպերատորորի ելք
        /// </summary>
        /// <returns></returns>
        public bool OperatorLogout()
        {
            return Manager.IsOperatorLogin && Manager.OperatorLogout();
        }
        /// <summary>
        /// Փակում է մենեջերի կապը
        /// </summary>
        public void Dispose()
        {
            if (Manager != null)
                Manager.Dispose();
        }
        #endregion Connections
    }
}
