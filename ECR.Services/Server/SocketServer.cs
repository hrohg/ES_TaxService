using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using CashReg.Helper;
using CashReg.Managers;
using CashReg.Models;
using ECR.Services.Helper;

namespace ECR.Services.Server
{
    public class SocketServer
    {
        #region Internal properties
        private Socket _clientSocket = null;
        private bool _stopClient;
        private Thread _clientListenerThread = null;
        private TcpListener _tcpListener;
        private string _ip;
        private static int _port;
        private IPAddress _address;
        private bool _isStarted;
        private string _password;
        private byte[] _passwordKey = new byte[24];
        private EcrConfig _config;
        // ՀԴՄ-ի հետ միաժամանակ աշխատում է մեկ կլիենտ (մուտքից մինչև ելք), մյուսները սպասում են հերթի
        private readonly SemaphoreSlim _ecrQueue = new SemaphoreSlim(1, 1);
        // Պետք է փոքր լինի կլիենտի սպասման ժամանակից (60 վրկ), որ կլիենտը հասցնի ստանալ EcrBusy պատասխանը
        private readonly int _queueTimeout = 45000;
        private string Password
        {
            get { return _password; }
            set
            {
                _password = value;
                _passwordKey = Encryption.GetSHA256Hash(value);
            }
        }
        #endregion //Internal properties

        #region External properties
        public byte[] PasswordKey { get { return _passwordKey; } private set { _passwordKey = value; } }

        public bool IsStarted
        {
            get { return _isStarted; }
            set { _isStarted = value; }
        }

        #endregion //External properies

        #region Constructors
        public SocketServer(EcrConfig config)
        {
            InitializeComponent(config);
        }
        #endregion //Constructors

        #region Internal methods
        private void InitializeComponent(EcrConfig config)
        {
            // Լոգը միացվում է միայն կոնֆիգի EnableLog-ով
            var logFilePath = config != null && config.EcrServiceSettings != null ? config.EcrServiceSettings.EnableLog : null;
            if (string.IsNullOrWhiteSpace(logFilePath)) EcrLogger.Disable();
            else EcrLogger.Enable(logFilePath);
            _config = config;
            if (_config == null || _config.EcrServiceSettings == null || !_config.EcrServiceSettings.IsActive)
            {
                OnLog("ECR service config is missing or inactive");
                return;
            }
            _config = config;
            _ip = _config.EcrServiceSettings.Ip;
            _port = _config.EcrServiceSettings.Port;
            _address = IPAddress.Parse(_ip);
            Password = _config.Password;
            IPEndPoint ipe = new IPEndPoint(_address, _port);
            _clientSocket = new Socket(ipe.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            OnLog(string.Format("ServerIP:{0} \n Server port:{1}", _ip, _port));
        }
        private void StartSocketListener()
        {
            if (_clientSocket == null) return;
            _isStarted = true;
            _tcpListener = new TcpListener(_address, _port);
            _clientListenerThread = new Thread(new ThreadStart(SocketListenerThreadStart));
            _clientListenerThread.Start();
        }
        private void SocketListenerThreadStart()
        {
            OnLog(string.Format("{0} ECR service started.", DateTime.Now));
            _tcpListener.Start();

            while (!_stopClient)
            {
                try
                {
                    TcpClient client = _tcpListener.AcceptTcpClient();
                    Thread clientThread = new Thread(new ParameterizedThreadStart(HandleClientComm));
                    clientThread.Start(client);
                }
                catch (SocketException se)
                {
                    // Stop()-ը ընդհատում է սպասումը, և ցիկլն ավարտվում է
                    if (_stopClient) break;
                    // Մեկ կլիենտի ձախողված միացումը չպետք է կանգնեցնի ծառայությունը մյուսների համար
                    OnLog("Listening " + DateTime.Now);
                    OnLog(se.Message);
                    Thread.Sleep(100);
                }
                catch (InvalidOperationException)
                {
                    // Listener-ը կանգնեցվել է սպասումն սկսելուց առաջ
                    break;
                }
            }
            if (IsStarted) Stop();
        }
        /// <summary>
        /// Կարդում է կլիենտի ամբողջ հարցումը՝ 12 բայթ վերնագիր, ապա վերնագրում նշված երկարությամբ մարմինը։
        /// Կապի փակման դեպքում վերադարձնում է null։
        /// </summary>
        private static byte[] ReadRequest(NetworkStream stream)
        {
            var header = new byte[12];
            if (!ReadExact(stream, header, 0, header.Length)) return null;
            var length = (header[10] << 8) | header[11];
            var request = new byte[12 + length];
            Buffer.BlockCopy(header, 0, request, 0, header.Length);
            if (!ReadExact(stream, request, 12, length)) return null;
            return request;
        }
        private static bool ReadExact(NetworkStream stream, byte[] buffer, int offset, int count)
        {
            while (count > 0)
            {
                var read = stream.Read(buffer, offset, count);
                if (read == 0) return false;
                offset += read;
                count -= read;
            }
            return true;
        }
        private void HandleClientComm(object o)
        {
            var client = o as TcpClient;
            if (client == null) return;
            // Կապը բաց է մնում մինչև logout-ը, ուստի կախված կլիենտի thread-ը փակվում է 60 վրկ անգործությունից հետո
            NetworkStream clientStream;
            try
            {
                client.ReceiveTimeout = 60000;
                clientStream = client.GetStream();
            }
            catch (Exception)
            {
                // Կլիենտն արդեն անջատվել է. առանց սրա thread-ի սխալը կփակեր ամբողջ ծառայությունը
                client.Close();
                return;
            }
            byte[] request = new byte[client.ReceiveBufferSize];
            byte[] response;
            var ecrRequest = new EcrRequestModel(request, PasswordKey);
            RequestsManager ecrRequestManager = null;
            // Կլիենտի սեսիայի բանալին՝ login-ի պատասխանից, որ կարողանանք ստուգել հարցումները մինչև ՀԴՄ ուղարկելը
            byte[] sessionKey = null;
            bool hasTurn = false;

            bool isListening = true;
            while (isListening)
            {
                try
                {
                    //blocks until a client sends a message
                    request = ReadRequest(clientStream);
                    if (request == null) break;
                    request = ecrRequest.ParseRequest(request);
                    switch (ecrRequest.Code)
                    {
                        case EcrExecuiteActions.GetOperatorsAndDepList:
                        case EcrExecuiteActions.OperatorLogin:
                            if (!hasTurn) hasTurn = _ecrQueue.Wait(_queueTimeout);
                            if (!hasTurn)
                            {
                                Send(client, new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.EcrBusy));
                                isListening = false;
                                break;
                            }
                            ecrRequestManager = ecrRequestManager ?? new RequestsManager(_config.Convert(), OnError, OnError);
                            if (!ecrRequestManager.IsConnected) ecrRequestManager.Connect();
                            if (!ecrRequestManager.IsConnected)
                            {
                                response = new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.NetworkConnectionError);
                                Send(client, response);
                                isListening = false;
                                break;
                            }
                            response = ForwardToEcr(ecrRequestManager, client, request);
                            if (response == null)
                            {
                                isListening = false;
                                break;
                            }
                            var responseModel = new EcrResponseModel(response, PasswordKey);
                            if (responseModel.HasResponse)
                            {
                                response = ecrRequestManager.TryReceiveResponse(responseModel.ResponseLength);
                                if (response == null)
                                {
                                    // Գլխագիրն արդեն ուղարկված է, կլիենտը ձախողումն իմանում է կապի փակումից
                                    isListening = false;
                                    break;
                                }
                                Send(client, response);
                                if (ecrRequest.Code == EcrExecuiteActions.OperatorLogin)
                                    sessionKey = RequestsManager.TryGetSessionKey(response, PasswordKey);
                            }
                            isListening = ecrRequest.Code == EcrExecuiteActions.OperatorLogin;
                            break;

                        case EcrExecuiteActions.LogoutOperator:
                            // 4.5.3 Logout-ին ՀԴՄ-ն պատասխան չի ուղարկում. հարցումը փոխանցվում է առանց պատասխանի սպասման,
                            // կլիենտին ոչինչ չի ուղարկվում, և կապը փակվում է
                            if (ecrRequestManager != null && ecrRequestManager.IsConnected)
                            {
                                ecrRequestManager.TrySendRequest(request);
                            }
                            isListening = false;
                            break;

                        case EcrExecuiteActions.PrintLatestTicket:
                        case EcrExecuiteActions.PrintEcrReport:
                        case EcrExecuiteActions.PrintReportX:
                        case EcrExecuiteActions.PrintReportZ:
                            if (ecrRequestManager == null || !ecrRequestManager.IsConnected)
                            {
                                response = new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.NetworkConnectionError);
                                Send(client, response);
                                isListening = false;
                                break;
                            }
                            // Կապը փակվում է միայն logout-ից հետո, որ կլիենտը կարողանա ավարտել սեսիան (կամ եթե ՀԴՄ-ն չի պատասխանել)
                            isListening = ForwardToEcr(ecrRequestManager, client, request) != null;
                            break;

                        case EcrExecuiteActions.CheckEcrConnection:
                            if (!hasTurn) hasTurn = _ecrQueue.Wait(_queueTimeout);
                            if (!hasTurn)
                            {
                                Send(client, new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.EcrBusy));
                                isListening = false;
                                break;
                            }
                            ecrRequestManager = ecrRequestManager ?? new RequestsManager(_config.Convert(), OnError, OnError);
                            if (!ecrRequestManager.IsConnected) ecrRequestManager.Connect();
                            response = new RequestBase(_passwordKey).GetResponse(ecrRequestManager.IsConnected ? EcrResponse.ResponseCodes.Ok : EcrResponse.ResponseCodes.NetworkConnectionError);
                            Send(client, response);
                            isListening = false;
                            break;

                        case EcrExecuiteActions.CheckConnection:
                            response = new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.Ok);
                            Send(client, response);
                            isListening = false;
                            break;

                        case EcrExecuiteActions.Zero:
                            isListening = false;
                            break;

                        case EcrExecuiteActions.PrintReceiptTicket:

                        case EcrExecuiteActions.PrintReturnTicket:

                        case EcrExecuiteActions.GetReceiptData:
                        case EcrExecuiteActions.PrintCash:
                        // Հարցում -> 11 բայթ գլխագիր -> (առկայության դեպքում) մարմին՝ նույն սխեման
                        case EcrExecuiteActions.ManageHeaderAndFooter:
                        case EcrExecuiteActions.ManageLogo:
                        case EcrExecuiteActions.GetEcrDateTime:
                        case EcrExecuiteActions.PrintBlankTicket:
                        case EcrExecuiteActions.SyncEcr:
                        case EcrExecuiteActions.GetPaymentSystems:
                        case EcrExecuiteActions.CheckEmark:

                            if (ecrRequestManager == null || !ecrRequestManager.IsConnected)
                            {
                                response = new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.EcrNetworkConnectionError);
                                Send(client, response);
                                isListening = false;
                                break;
                            }
                            // 4.6.3. սխալ տողերով էջագլուխ/էջատակը ՀԴՄ չի ուղարկվում
                            if (ecrRequest.Code == EcrExecuiteActions.ManageHeaderAndFooter && sessionKey != null && request.Length > 12)
                            {
                                var body = new byte[request.Length - 12];
                                Buffer.BlockCopy(request, 12, body, 0, body.Length);
                                if (RequestsManager.ValidateReceiptHeaderFooterRequest(body, sessionKey) != null)
                                {
                                    response = new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.EcrRequestException);
                                    Send(client, response);
                                    // Կապը բաց է մնում, կլիենտը հաջորդիվ ուղարկում է logout (3)
                                    isListening = true;
                                    break;
                                }
                            }
                            response = ForwardToEcr(ecrRequestManager, client, request);
                            if (response == null)
                            {
                                isListening = false;
                                break;
                            }
                            responseModel = new EcrResponseModel(response, PasswordKey);
                            if (responseModel.HasResponse)
                            {
                                response = ecrRequestManager.TryReceiveResponse(responseModel.ResponseLength);
                                if (response == null)
                                {
                                    // Գլխագիրն արդեն ուղարկված է, կլիենտը ձախողումն իմանում է կապի փակումից
                                    isListening = false;
                                    break;
                                }
                                Send(client, response);
                            }
                            // Կապը բաց է մնում, կլիենտը հաջորդիվ ուղարկում է logout (3)
                            isListening = true;
                            break;

                        // Ներքին կոդեր, ՀԴՄ արձանագրությունում չկան. կլիենտը ստանում է 404 (սխալ գործողության կոդ),
                        // և կապը փակվում է, որպեսզի կլիենտը չսպասի պատասխանի մինչև timeout
                        case EcrExecuiteActions.GetOperatorsList:
                        case EcrExecuiteActions.GetDepsList:
                        case EcrExecuiteActions.CashIn:
                        case EcrExecuiteActions.CashWithdrawal:
                            response = new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.ERROR_BAD_OP_CODE);
                            Send(client, response);
                            isListening = false;
                            break;
                        default:
                            isListening = false;
                            break;
                    }
                }
                catch
                {
                    break;
                    //a socket error has occured
                }
            }
            try
            {
                if (ecrRequestManager != null) ecrRequestManager.Dispose();
            }
            finally
            {
                // Հերթը հաջորդին է անցնում միայն ՀԴՄ-ի կապը փակելուց հետո
                if (hasTurn) _ecrQueue.Release();
            }
            client.Close();
        }

        /// <summary>
        /// Հարցումը փոխանցում է ՀԴՄ-ին և պատասխանի 11 բայթանոց գլխագիրը՝ կլիենտին։
        /// Եթե ՀԴՄ-ն չի պատասխանում, կլիենտին ուղարկում է EcrNetworkConnectionError (13) և վերադարձնում null
        /// </summary>
        private byte[] ForwardToEcr(RequestsManager ecrRequestManager, TcpClient client, byte[] request)
        {
            var header = ecrRequestManager.TrySendRequest(request) ? ecrRequestManager.TryReceiveResponse() : null;
            Send(client, header ?? new RequestBase(_passwordKey).GetResponse(EcrResponse.ResponseCodes.EcrNetworkConnectionError));
            return header;
        }

        private void OnError(string message)
        {
            // Ծառայությունում արտաքին callback չկա, իսկ MessageBox-ը Session 0-ում կարգելափակեր thread-ը։
            // Կլիենտը սխալը ստանում է արձանագրության պատասխանի կոդով։
        }

        private void Send(TcpClient client, byte[] response)
        {
            if (!client.Connected) return;
            client.Client.SendBufferSize = response.Length;
            client.Client.BeginSend(response, 0, response.Length, SocketFlags.None, null, null);
        }
        private static void SendCallback(IAsyncResult ar)
        {
            try
            {
                // Retrieve the socket from the state object.
                Socket client = (Socket)ar.AsyncState;

                // Complete sending the data to the remote device.
                int bytesSent = client.EndSend(ar);
                Console.WriteLine("Sent {0} bytes to server.", bytesSent);

                // Signal that all bytes have been sent.
                //sendDone.Set();
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
        }
        private void StopSocketListener()
        {
            var clientSocket = _clientSocket;
            if (clientSocket != null)
            {
                _stopClient = true;
                // Listener thread-ը ցիկլի վերջում նորից Stop() չի կանչի
                _isStarted = false;

                // AcceptTcpClient-ը արգելափակված է. TcpListener.Stop()-ը այն ընդհատում է, և listener thread-ը դուրս է գալիս ցիկլից
                if (_tcpListener != null) _tcpListener.Stop();

                // _clientSocket-ը երբեք չի միացվում, իսկ Disconnect-ը չմիացված socket-ի վրա exception է նետում
                clientSocket.Close();

                var listenerThread = _clientListenerThread;
                if (listenerThread != null && listenerThread != Thread.CurrentThread)
                {
                    // Wait for one second for the the thread to stop.
                    listenerThread.Join(1000);

                    // If still alive; Get rid of the thread.
                    if (listenerThread.IsAlive)
                    {
                        listenerThread.Abort();
                    }
                }
                _clientListenerThread = null;
                _clientSocket = null;
            }
        }

        private void OnLog(string message)
        {
            EcrLogger.Log(message);
        }
        #endregion //Internal methods

        #region External methods

        public void Start()
        {
            if (_clientSocket == null)
            {
                OnLog(string.Format("{0} ECR service client socket was null.", DateTime.Now));
                Stop();
                return;
            }
            StartSocketListener();
        }

        public void Stop()
        {
            StopSocketListener();
            IsStarted = false;
            OnLog(string.Format("{0} ECR service stopped.", DateTime.Now));
        }

        #endregion //External methods















        //public void StartServer()
        //{
        //    File.Create(@"D:\MyProjects\ES\ES-TaxService\ECR.Services\bin\Debug\text.txt");
        //    if (m_server != null)
        //    {
        //        // Create a ArrayList for storing SocketListeners before
        //        // starting the server.
        //        m_socketListenersList = new ArrayList();

        //        // Start the Server and start the thread to listen client 
        //        // requests.
        //        m_server.Start();
        //        m_serverThread = new Thread(new ThreadStart(ServerThreadStart));
        //        m_serverThread.Start();

        //        // Create a low priority thread that checks and deletes client
        //        // SocktConnection objcts that are marked for deletion.
        //        m_purgingThread = new Thread(new ThreadStart(PurgingThreadStart));
        //        m_purgingThread.Priority = ThreadPriority.Lowest;
        //        m_purgingThread.Start();
        //    }
        //}

        /// <summary>
        /// Method that stops the TCP/IP Server.
        /// </summary>
        //public void StopServer()
        //{
        //    if (m_server != null)
        //    {
        //        // It is important to Stop the server first before doing
        //        // any cleanup. If not so, clients might being added as
        //        // server is running, but supporting data structures
        //        // (such as m_socketListenersList) are cleared. This might
        //        // cause exceptions.

        //        // Stop the TCP/IP Server.
        //        m_stopServer = true;
        //        m_server.Stop();

        //        // Wait for one second for the the thread to stop.
        //        m_serverThread.Join(1000);

        //        // If still alive; Get rid of the thread.
        //        if (m_serverThread.IsAlive)
        //        {
        //            m_serverThread.Abort();
        //        }
        //        m_serverThread = null;

        //        m_stopPurging = true;
        //        m_purgingThread.Join(1000);
        //        if (m_purgingThread.IsAlive)
        //        {
        //            m_purgingThread.Abort();
        //        }
        //        m_purgingThread = null;

        //        // Free Server Object.
        //        m_server = null;

        //        // Stop All clients.
        //        StopAllSocketListers();
        //    }
        //}


        /// <summary>
        /// Method that stops all clients and clears the list.
        /// </summary>
        //private void StopAllSocketListers()
        //{
        //    foreach (ECRTCPSocketListener socketListener
        //                 in m_socketListenersList)
        //    {
        //        socketListener.StopSocketListener();
        //    }
        //    // Remove all elements from the list.
        //    m_socketListenersList.Clear();
        //    m_socketListenersList = null;
        //}

        /// <summary>
        /// TCP/IP Server Thread that is listening for clients.
        /// </summary>
        //private void ServerThreadStart()
        //{
        //    // Client Socket variable;
        //    Socket clientSocket = null;
        //    ECRTCPSocketListener socketListener = null;
        //    while (!m_stopServer)
        //    {
        //        try
        //        {
        //            // Wait for any client requests and if there is any 
        //            // request from any client accept it (Wait indefinitely).
        //            clientSocket = m_server.AcceptSocket();

        //            // Create a SocketListener object for the client.
        //            socketListener = new ECRTCPSocketListener(clientSocket);

        //            // Add the socket listener to an array list in a thread 
        //            // safe fashon.
        //            //Monitor.Enter(m_socketListenersList);
        //            lock (m_socketListenersList)
        //            {
        //                m_socketListenersList.Add(socketListener);
        //            }
        //            //Monitor.Exit(m_socketListenersList);

        //            // Start a communicating with the client in a different
        //            // thread.
        //            socketListener.StartSocketListener();
        //        }
        //        catch (SocketException se)
        //        {
        //            m_stopServer = true;
        //        }
        //    }
        //}

        /// <summary>
        /// Thread method for purging Client Listeneres that are marked for
        /// deletion (i.e. clients with socket connection closed). This thead
        /// is a low priority thread and sleeps for 10 seconds and then check
        /// for any client SocketConnection obects which are obselete and 
        /// marked for deletion.
        /// </summary>
        //private void PurgingThreadStart()
        //{
        //    while (!m_stopPurging)
        //    {
        //        ArrayList deleteList = new ArrayList();

        //        // Check for any clients SocketListeners that are to be
        //        // deleted and put them in a separate list in a thread sage
        //        // fashon.
        //        //Monitor.Enter(m_socketListenersList);
        //        lock (m_socketListenersList)
        //        {
        //            foreach (ECRTCPSocketListener socketListener
        //                         in m_socketListenersList)
        //            {
        //                if (socketListener.IsMarkedForDeletion())
        //                {
        //                    deleteList.Add(socketListener);
        //                    socketListener.StopSocketListener();
        //                }
        //            }

        //            // Delete all the client SocketConnection ojects which are
        //            // in marked for deletion and are in the delete list.
        //            for (int i = 0; i < deleteList.Count; ++i)
        //            {
        //                m_socketListenersList.Remove(deleteList[i]);
        //            }
        //        }
        //        //Monitor.Exit(m_socketListenersList);

        //        deleteList = null;
        //        Thread.Sleep(10000);
        //    }
        //}
    }
}
