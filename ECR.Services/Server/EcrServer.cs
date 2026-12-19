using System.Net.Sockets;
using System.ServiceProcess;
using ECR.Services.Helper;

namespace ECR.Services.Server
{
    partial class EcrServer : ServiceBase
    {
        #region Internal properties
        // _clientSocket-ը օգտագործվում է EcrServer.Designer.cs-ի InitializeComponent(config)-ում
        private Socket _clientSocket = null;
        private EcrConfig _config;
        private SocketServer _server;
        #endregion //Internal properties

        #region External properties

        #endregion //External properies

        #region Constructors
        public EcrServer()
        {
            // ServiceName-ը պետք է տրվի մինչև ServiceBase.Run, Run-ից հետո այն փոխել հնարավոր չէ
            this.ServiceName = "EsEcrServer";
        }
        #endregion //Constructors

        #region Internal methods

        protected override void OnStart(string[] args)
        {
            // Կոնֆիգը կարդացվում է ամեն մեկնարկի ժամանակ, որ վերագործարկումը թարմ կոնֆիգ վերցնի
            _config = ConfigSettings.GetEcrConfig();
            // Լոգը միացվում է միայն կոնֆիգի EnableLog-ով
            var logFilePath = _config != null && _config.EcrServiceSettings != null ? _config.EcrServiceSettings.EnableLog : null;
            if (string.IsNullOrWhiteSpace(logFilePath)) CashReg.Helper.EcrLogger.Disable();
            else CashReg.Helper.EcrLogger.Enable(logFilePath);
            CashReg.Helper.EcrLogger.Log("Starting ECR service");
            _server = new SocketServer(_config);
            _server.Start();

        }

        protected override void OnStop()
        {
            if (_server != null) _server.Stop();
            CashReg.Helper.EcrLogger.Log("Stopped");
        }
        #endregion //Internal methods

        #region External methods
        #endregion //External methods
    }
}
