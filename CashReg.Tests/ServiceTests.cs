using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CashReg.Adapters;
using CashReg.Managers;
using ECR.Services.Helper;
using ECR.Services.Server;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Codes = CashReg.Helper.EcrResponse.ResponseCodes;

namespace CashReg.Tests
{
    /// <summary>
    /// Ծրագիր → ECR.Services → ՀԴՄ. իսկական SocketServer-ը՝ կեղծ ՀԴՄ-ով
    /// </summary>
    [TestClass]
    public class ServiceTests
    {
        private FakeEcr _ecr;
        private SocketServer _server;
        private int _port;

        [TestInitialize]
        public void Start()
        {
            _ecr = new FakeEcr();
            _port = FakeEcr.FreePort();
            _server = CreateServer(_ecr.Port);
        }

        [TestCleanup]
        public void Stop()
        {
            _server.Stop();
            _ecr.Dispose();
        }

        private SocketServer CreateServer(int ecrPort, int queueTimeout = 0)
        {
            var server = new SocketServer(new EcrConfig
            {
                Ip = "127.0.0.1",
                Port = ecrPort,
                Password = FakeEcr.Password,
                EcrServiceSettings = new EcrServiceSettings("127.0.0.1", _port, true)
            });
            if (queueTimeout > 0) Field("_queueTimeout").SetValue(server, queueTimeout);
            server.Start();
            // Start()-ը չի սպասում, մինչև listener-ը բացվի
            Assert.IsTrue(SpinWait.SpinUntil(() => ((TcpListener)Field("_tcpListener").GetValue(server)).Server.IsBound, 3000));
            return server;
        }

        private static FieldInfo Field(string name)
        {
            var field = typeof(SocketServer).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            return field;
        }

        private Codes Print()
        {
            var adapter = new EcrPrintTicketAdapter(FakeEcr.Settings(_port), m => { }, e => { });
            var ok = adapter.PrintBlankTicket();
            Assert.AreEqual(ok, adapter.Result.Code == Codes.Ok);
            return adapter.Result.Code;
        }

        private Codes[] PrintAtOnce(int clients)
        {
            var tasks = Enumerable.Range(0, clients)
                .Select(i => Task.Factory.StartNew<Codes>(Print, TaskCreationOptions.LongRunning)).ToArray();
            Assert.IsTrue(Task.WaitAll(tasks, 30000), "clients are still waiting");
            return tasks.Select(t => t.Result).ToArray();
        }

        [TestMethod]
        public void Print_And_EcrError_PassThroughTheService()
        {
            Assert.AreEqual(Codes.Ok, Print());
            _ecr.ErrorCode = (int)Codes.PRINT_RECEIPT_NO_DEPT;
            _ecr.Mode = FakeEcrMode.Error;
            Assert.AreEqual(Codes.PRINT_RECEIPT_NO_DEPT, Print());
        }

        [TestMethod]
        public void LostEcr_IsReportedAsEcrNetworkError()
        {
            foreach (var mode in new[] { FakeEcrMode.Close, FakeEcrMode.Reset, FakeEcrMode.CloseOnLogin })
            {
                _ecr.Mode = mode;
                Assert.AreEqual(Codes.EcrNetworkConnectionError, Print(), mode.ToString());
            }
            _ecr.Mode = FakeEcrMode.Ok;
            Assert.AreEqual(Codes.Ok, Print(), "after the ECR is back");
        }

        [TestMethod]
        public void SimultaneousClients_AreQueued()
        {
            _ecr.SingleConnection = true;
            _ecr.OperationMs = 300;
            var results = PrintAtOnce(5);
            Assert.IsTrue(results.All(r => r == Codes.Ok), string.Join(", ", results));
            Assert.AreEqual(1, _ecr.MaxActive);
            Assert.AreEqual(5, _ecr.Operations.Count());
        }

        [TestMethod]
        public void QueueWaitExpired_IsEcrBusy_AndNothingIsPrinted()
        {
            _server.Stop();
            _server = CreateServer(_ecr.Port, 500);
            _ecr.OperationMs = 2000;
            var results = PrintAtOnce(3);
            Assert.AreEqual(1, results.Count(r => r == Codes.Ok), string.Join(", ", results));
            Assert.AreEqual(2, results.Count(r => r == Codes.EcrBusy), string.Join(", ", results));
            Assert.AreEqual(1, _ecr.Operations.Count());
        }

        [TestMethod]
        public void ClientGoneWithoutLogout_ReleasesTheQueue()
        {
            var manager = new RequestsManager(FakeEcr.Settings(_port), m => { }, m => { });
            Assert.IsTrue(manager.OperatorLogin());
            manager.Disconnect();
            var print = Task.Factory.StartNew<Codes>(Print, TaskCreationOptions.LongRunning);
            Assert.IsTrue(print.Wait(5000), "the queue is still taken");
            Assert.AreEqual(Codes.Ok, print.Result);
        }

        [TestMethod]
        public void AcceptFailure_DoesNotStopTheService()
        {
            // Ոչ արգելափակող listener-ի AcceptTcpClient-ը նետում է SocketException, երբ սպասող կլիենտ չկա
            var field = Field("_tcpListener");
            var listener = field.GetValue(_server);
            var failing = new TcpListener(IPAddress.Loopback, 0);
            failing.Start();
            failing.Server.Blocking = false;
            field.SetValue(_server, failing);
            Assert.AreEqual(Codes.Ok, Print()); // այս կլիենտից հետո ցիկլն անցնում է ձախողվող listener-ին
            Thread.Sleep(300);
            field.SetValue(_server, listener);
            var print = Task.Factory.StartNew<Codes>(Print, TaskCreationOptions.LongRunning);
            var finished = print.Wait(5000);
            failing.Stop();
            Assert.IsTrue(finished, "the service no longer accepts clients");
            Assert.AreEqual(Codes.Ok, print.Result);
        }

        [TestMethod]
        public void ServiceCheck_ReportsTheEcrState()
        {
            var messages = new List<string>();
            var adapter = new EcrConnectionAdapter(FakeEcr.Settings(_port), messages.Add, e => { });
            Assert.IsTrue(adapter.TryEcrConnection());

            _ecr.Dispose(); // ՀԴՄ-ն անջատված է, ծառայությունը՝ ոչ
            adapter = new EcrConnectionAdapter(FakeEcr.Settings(_port), messages.Add, e => { });
            Assert.IsFalse(adapter.TryEcrConnection());
            Assert.AreEqual(Codes.NetworkConnectionError, adapter.Result.Code);
            Assert.AreEqual(2, messages.Count);
        }
    }
}
