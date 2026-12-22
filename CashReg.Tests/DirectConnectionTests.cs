using System;
using System.Collections.Generic;
using System.Linq;
using CashReg.Adapters;
using CashReg.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Codes = CashReg.Helper.EcrResponse.ResponseCodes;

namespace CashReg.Tests
{
    /// <summary>
    /// Ծրագիր → ՀԴՄ ուղիղ կապ. արդյունքի կոդերը և հաղորդագրությունները
    /// </summary>
    [TestClass]
    public class DirectConnectionTests
    {
        private readonly List<string> _messages = new List<string>();

        private sealed class Operation
        {
            public string Name;
            /// <summary>true՝ հաջողվել է</summary>
            public Func<EcrSettings, Action<string>, Tuple<bool, EcrResponse>> Run;
            /// <summary>Սպասվող կոդը, երբ կապը կտրվում է</summary>
            public Codes LostCode;
            /// <summary>Պատասխանի մարմինը չի օգտագործվում. գլխագրի Ok-ը բավարար է</summary>
            public bool HeaderIsEnough;
        }

        private static Operation Op<T>(string name, Func<EcrSettings, Action<string>, Action<Exception>, T> create, Func<T, bool> run, Codes lostCode, bool headerIsEnough) where T : EcrAdapterBase
        {
            return new Operation
            {
                Name = name,
                LostCode = lostCode,
                HeaderIsEnough = headerIsEnough,
                Run = (settings, message) =>
                {
                    var adapter = create(settings, message, ex => message(ex.Message));
                    try
                    {
                        var ok = run(adapter);
                        return Tuple.Create(ok, adapter.Result);
                    }
                    finally { adapter.Dispose(); }
                }
            };
        }

        private static readonly Operation[] Operations =
        {
            Op("PrintReceiptLatestCopy", (s, m, e) => new EcrPrintTicketAdapter(s, m, e), a => a.PrintReceiptLatestCopy(), Codes.EcrRequestException, true),
            Op("PrintBlankTicket", (s, m, e) => new EcrPrintTicketAdapter(s, m, e), a => a.PrintBlankTicket(), Codes.EcrRequestException, true),
            Op("EcrSyncronization", (s, m, e) => new EcrConfigAdapter(s, m, e), a => a.EcrSyncronization(), Codes.EcrRequestException, true),
            Op("ConfigureReceiptHeaderFooter", (s, m, e) => new EcrConfigAdapter(s, m, e), a => a.ConfigureReceiptHeaderFooter(null, null), Codes.EcrRequestException, true),
            Op("SetCash", (s, m, e) => new EcrCashWithdrawalAdapter(s, m, e), a => a.SetCash(IsCashInEnum.CashInReceipt, 10, "test"), Codes.EcrRequestException, true),
            Op("CheckEmark", (s, m, e) => new EcrDataAdapter(s, m, e), a => a.CheckEmark("0104850001234567215abcDEF12345"), Codes.NetworkConnectionError, true),
            Op("GetEcrDateTime", (s, m, e) => new EcrDataAdapter(s, m, e), a => a.GetEcrDateTime() != null, Codes.NetworkConnectionError, false),
            Op("GetPaymentSystems", (s, m, e) => new EcrDataAdapter(s, m, e), a => a.GetPaymentSystems() != null, Codes.NetworkConnectionError, false),
            Op("GetReceiptReturnTicket", (s, m, e) => new EcrReturnTicketAdapter(s, m, e), a => a.GetReceiptReturnTicket("5", null) != null, Codes.EcrResponceException, false),
            Op("PrintPrepaymentTicket", (s, m, e) => new EcrPrintTicketAdapter(s, m, e), a => a.PrintPrepaymentTicket(new EcrPaid { PaidAmount = 100 }, null) != null, Codes.EcrRequestException, false),
            Op("GetReport", (s, m, e) => new EcrReportAdapter(s, m, e), a => a.GetReport(ReportType.X, 0, 1), Codes.EcrRequestException, true)
        };

        private Tuple<bool, EcrResponse> Run(Operation operation, int port)
        {
            _messages.Clear();
            return operation.Run(FakeEcr.Settings(port), _messages.Add);
        }

        [TestMethod]
        public void OperationsSucceed_AndEndWithLogout()
        {
            foreach (var operation in Operations.Where(o => o.HeaderIsEnough))
            {
                using (var ecr = new FakeEcr())
                {
                    var result = Run(operation, ecr.Port);
                    Assert.IsTrue(result.Item1, operation.Name);
                    Assert.AreEqual(Codes.Ok, result.Item2.Code, operation.Name);
                    Assert.AreEqual(0, _messages.Count, operation.Name);
                    // Logout-ին պատասխան չկա, ուստի ՀԴՄ-ն այն կարող է կարդալ մի փոքր ուշ
                    Assert.IsTrue(System.Threading.SpinWait.SpinUntil(() => ecr.Codes.LastOrDefault() == FakeEcr.LogoutCode, 2000), operation.Name + ": logout");
                    Assert.AreEqual(1, ecr.Operations.Count(), operation.Name);
                }
            }
        }

        [TestMethod]
        public void EcrErrorCode_ReachesResult()
        {
            foreach (var operation in Operations)
            {
                using (var ecr = new FakeEcr(FakeEcrMode.Error) { ErrorCode = (int)Codes.PRINT_RECEIPT_NO_DEPT })
                {
                    var result = Run(operation, ecr.Port);
                    Assert.IsFalse(result.Item1, operation.Name);
                    if (operation.Name != "PrintPrepaymentTicket") // կտրոնի տպումը պահում է EcrResponceException, իսկ կոդը՝ հաղորդագրության մեջ
                        Assert.AreEqual(Codes.PRINT_RECEIPT_NO_DEPT, result.Item2.Code, operation.Name);
                    else
                        StringAssert.Contains(_messages.Single(), "151");
                }
            }
        }

        [TestMethod]
        public void ConnectionLostAfterLogin_IsNeverOk_AndIsReportedOnce()
        {
            foreach (var mode in new[] { FakeEcrMode.Close, FakeEcrMode.Reset })
            foreach (var operation in Operations)
            {
                using (var ecr = new FakeEcr(mode))
                {
                    var name = operation.Name + " / " + mode;
                    var result = Run(operation, ecr.Port);
                    Assert.IsFalse(result.Item1, name);
                    Assert.AreEqual(operation.LostCode, result.Item2.Code, name);
                    Assert.AreEqual(1, _messages.Count, name);
                }
            }
        }

        [TestMethod]
        public void ConfirmedOperation_StaysSuccessful_WhenOnlyTheBodyIsLost()
        {
            foreach (var operation in Operations)
            {
                using (var ecr = new FakeEcr(FakeEcrMode.CloseInBody))
                {
                    var result = Run(operation, ecr.Port);
                    Assert.AreEqual(operation.HeaderIsEnough, result.Item1, operation.Name);
                    Assert.AreEqual(operation.HeaderIsEnough, result.Item2.Code == Codes.Ok, operation.Name);
                }
            }
        }

        [TestMethod]
        public void ConnectionLostDuringLogin_IsNetworkError()
        {
            foreach (var mode in new[] { FakeEcrMode.CloseOnLogin, FakeEcrMode.CloseInLoginBody })
            {
                using (var ecr = new FakeEcr(mode))
                {
                    var result = Run(Operations.Single(o => o.Name == "PrintBlankTicket"), ecr.Port);
                    Assert.IsFalse(result.Item1, mode.ToString());
                    Assert.AreEqual(Codes.NetworkConnectionError, result.Item2.Code, mode.ToString());
                    Assert.AreEqual(1, _messages.Count, mode.ToString());
                    Assert.AreEqual(0, ecr.Operations.Count(), mode.ToString());
                }
            }
        }

        [TestMethod]
        public void MissingIp_IsSettingsError()
        {
            var settings = FakeEcr.Settings(1);
            settings.Ip = "";
            var adapter = new EcrPrintTicketAdapter(settings, _messages.Add, ex => { });
            Assert.IsFalse(adapter.PrintBlankTicket());
            Assert.AreEqual(Codes.EcrSettingsError, adapter.Result.Code);
        }
    }
}
