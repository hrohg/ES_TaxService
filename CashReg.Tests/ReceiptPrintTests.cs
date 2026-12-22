using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CashReg.Adapters;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Managers;
using CashReg.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Codes = CashReg.Helper.EcrResponse.ResponseCodes;

namespace CashReg.Tests
{
    /// <summary>
    /// Ապրանքներով կտրոնի և վերադարձի կտրոնի տպում. ինչ է իրականում ուղարկվում ՀԴՄ-ին և ինչ է ստանում ծրագիրը
    /// </summary>
    [TestClass]
    public class ReceiptPrintTests
    {
        private const int Print = ManagerBase.OP_PRINT_RECEIPT;
        private const int Return = ManagerBase.OP_PRINT_RETURN_RECEIPT;
        private const int GetReceipt = ManagerBase.OP_GET_RECEIPT_DATA;

        private const string Printed = "{\"rseq\":15,\"crn\":\"53000001\",\"fiscal\":\"98765432\",\"total\":900.5,\"change\":99.5}";
        // 3 հատ, ընդհանուր 900 (զեղչով). վճարված է 500 կանխիկ և 400 քարտով
        private const string SoldTicket = "{\"rseq\":7,\"saleType\":\"2\",\"cash\":\"500\",\"card\":\"400\"," +
                                          "\"totals\":[{\"rpid\":\"1\",\"gn\":\"Հաց\",\"qty\":\"3\",\"p\":\"400\",\"tt\":\"900\"}]}";
        private const string PrepaymentTicket = "{\"rseq\":7,\"saleType\":\"3\",\"cash\":\"1000\",\"card\":\"0\"}";

        private readonly List<string> _messages = new List<string>();
        private FakeEcr _ecr;

        [TestInitialize]
        public void Start()
        {
            _ecr = new FakeEcr();
            _ecr.Bodies[Print] = Printed;
            _ecr.Bodies[Return] = Printed;
            _ecr.Bodies[GetReceipt] = SoldTicket;
        }

        [TestCleanup]
        public void Stop()
        {
            _ecr.Dispose();
        }

        private EcrResponse _result;

        private ResponseReceiptModel PrintReceipt(IEcrTickedAdditonalData data = null)
        {
            var products = new List<IEcrProduct>
            {
                new EcrProduct("001", "Հաց", "հատ") { dep = 2, qty = 2.5m, price = 400.25m, adgCode = "1905", discount = 10, discountType = 8 },
                new EcrProduct("002", "Կաթ", "լիտր") { dep = 2, qty = 1, price = 500 }
            };
            var adapter = new EcrPrintTicketAdapter(Settings(), _messages.Add, e => { });
            var response = adapter.PrintReceiptTicket(products, new EcrPaid { PaidAmount = 600, PaidAmountCard = 400.5, UseExtPos = true }, data);
            _result = adapter.Result;
            return response;
        }

        private ResponseReceiptModel PrintReturn(IEcrReturnItem[] items, EcrPaid paid, string crn = null, IReturnReceiptResponseModel ticket = null)
        {
            var adapter = new EcrReturnTicketAdapter(Settings(), _messages.Add, e => { });
            var response = adapter.PrintReceiptReturnTicket(7, items, paid, crn, ticket);
            _result = adapter.Result;
            return response;
        }

        private ResponseReceiptModel PrintPrepaymentReturn(double? cash, double? card)
        {
            var adapter = new EcrReturnTicketAdapter(Settings(), _messages.Add, e => { });
            var response = adapter.PrintPrepaymentReturnTicket(7, cash, card, null, null);
            _result = adapter.Result;
            return response;
        }

        private EcrSettings Settings()
        {
            var settings = FakeEcr.Settings(_ecr.Port);
            settings.Crn = "53000001";
            return settings;
        }

        private static IEcrReturnItem[] Items(double quantity)
        {
            return new IEcrReturnItem[] { new ReturnItem(1, quantity) };
        }

        private static void AreEqual(double expected, IDictionary<string, object> request, string field)
        {
            Assert.IsTrue(request.ContainsKey(field), field);
            Assert.AreEqual(expected, Convert.ToDouble(request[field]), 0.0001, field);
        }

        private static void IsNull(IDictionary<string, object> request, string field)
        {
            Assert.IsTrue(!request.ContainsKey(field) || request[field] == null, field);
        }

        [TestMethod]
        public void Receipt_SendsProductsAndAmounts_AndReadsTheAnswer()
        {
            var response = PrintReceipt(new EcrTickedAdditionalData { PartnerTin = "01234567", EMarks = new[] { "mark1" } });

            Assert.AreEqual(Codes.Ok, _result.Code);
            Assert.AreEqual(0, _messages.Count);
            Assert.AreEqual(15L, response.Rseq);
            Assert.AreEqual("53000001", response.Crn);
            Assert.AreEqual("98765432", response.Fiscal);
            Assert.AreEqual(900.5, response.Total);
            Assert.AreEqual(99.5, response.Change);

            var request = _ecr.Requests(Print).Single();
            AreEqual(2, request, "mode");
            AreEqual(600, request, "paidAmount");
            AreEqual(400.5, request, "paidAmountCard");
            AreEqual(0, request, "partialAmount");
            AreEqual(0, request, "prePaymentAmount");
            Assert.AreEqual(true, request["useExtPOS"]);
            Assert.AreEqual("01234567", request["partnerTin"]);
            Assert.AreEqual("mark1", ((System.Collections.IEnumerable)request["eMarks"]).Cast<string>().Single());

            var items = ((System.Collections.IEnumerable)request["items"]).Cast<IDictionary<string, object>>().ToArray();
            Assert.AreEqual(2, items.Length);
            Assert.AreEqual("001", items[0]["productCode"]);
            Assert.AreEqual("Հաց", items[0]["productName"]);
            Assert.AreEqual("հատ", items[0]["unit"]);
            Assert.AreEqual("1905", items[0]["adgCode"]);
            AreEqual(2, items[0], "dep");
            AreEqual(2.5, items[0], "qty");
            AreEqual(400.25, items[0], "price");
            AreEqual(10, items[0], "discount");
            AreEqual(8, items[0], "discountType");
            Assert.AreEqual("002", items[1]["productCode"]);
            IsNull(items[1], "discount");
        }

        [TestMethod]
        public void Receipt_WorksWithoutAdditionalData()
        {
            Assert.IsNotNull(PrintReceipt());
            var request = _ecr.Requests(Print).Single();
            IsNull(request, "partnerTin");
            IsNull(request, "eMarks");
        }

        [TestMethod]
        public void FailedReceiptAndReturn_AreNeverOk_AndAreReportedOnce()
        {
            _ecr.ErrorCode = (int)Codes.PRINT_RECEIPT_NO_DEPT;
            foreach (var mode in new[] { FakeEcrMode.Error, FakeEcrMode.Close, FakeEcrMode.Reset, FakeEcrMode.CloseInBody })
            {
                _ecr.Mode = mode;
                foreach (var print in new Func<ResponseReceiptModel>[] { () => PrintReceipt(), () => PrintReturn(null, null) })
                {
                    _messages.Clear();
                    Assert.IsNull(print(), mode.ToString());
                    Assert.AreNotEqual(Codes.Ok, _result.Code, mode.ToString());
                    Assert.AreEqual(1, _messages.Count, mode.ToString());
                    if (mode == FakeEcrMode.Error) StringAssert.Contains(_messages[0], "151");
                }
            }
            // Ձախողված տպումը երբեք ինքնաբերաբար չի կրկնվում, այլապես կարող է տպվել երկու կտրոն
            Assert.AreEqual(4, _ecr.Codes.Count(c => c == Print));
            Assert.AreEqual(4, _ecr.Codes.Count(c => c == Return));
        }

        [TestMethod]
        public void FullReturn_SendsOnlyTheTicketNumber()
        {
            var response = PrintReturn(null, new EcrPaid { PaidAmount = 900 });
            Assert.AreEqual(Codes.Ok, _result.Code);
            Assert.AreEqual(15L, response.Rseq);

            CollectionAssert.AreEqual(new[] { Return }, _ecr.Operations.ToArray());
            var request = _ecr.Requests(Return).Single();
            AreEqual(7, request, "returnTicketId");
            Assert.AreEqual("53000001", request["crn"]);
            foreach (var field in new[] { "returnItemList", "cashAmountForReturn", "cardAmountForReturn", "prePaymentAmountForReturn" })
                IsNull(request, field);
        }

        [TestMethod]
        public void PartialReturn_ChecksTheTicket_ThenSendsItemsAndAmounts()
        {
            var response = PrintReturn(Items(2), new EcrPaid { PaidAmount = 200, PaidAmountCard = 400 }, "53000002");
            Assert.AreEqual(Codes.Ok, _result.Code);
            Assert.IsNotNull(response);

            CollectionAssert.AreEqual(new[] { GetReceipt, Return }, _ecr.Operations.ToArray());
            Assert.AreEqual("53000002", _ecr.Requests(GetReceipt).Single()["crn"]);
            var request = _ecr.Requests(Return).Single();
            Assert.AreEqual("53000002", request["crn"]);
            AreEqual(200, request, "cashAmountForReturn");
            AreEqual(400, request, "cardAmountForReturn");
            IsNull(request, "prePaymentAmountForReturn");
            var item = ((System.Collections.IEnumerable)request["returnItemList"]).Cast<IDictionary<string, object>>().Single();
            AreEqual(1, item, "rpid");
            AreEqual(2, item, "quantity");
        }

        [TestMethod]
        public void PartialReturn_WithTheTicketAlreadyLoaded_DoesNotAskForItAgain()
        {
            var ticket = new ReturnReceiptResponseModel
            {
                rseq = 7,
                cash = "900",
                totals = new[] { new TotalModel { rpid = "1", gn = "Հաց", qty = "3", p = "400", tt = "900" } }
            };
            Assert.IsNotNull(PrintReturn(Items(1), new EcrPaid { PaidAmount = 300 }, null, ticket));
            CollectionAssert.AreEqual(new[] { Return }, _ecr.Operations.ToArray());
        }

        [TestMethod]
        public void PartialReturn_DoesNotSendEmptyRrnAndTerminalId()
        {
            Assert.IsNotNull(PrintReturn(Items(1), new EcrPaid { PaidAmountCard = 300 }));
            var request = _ecr.Requests(Return).Single();
            // Հարցման դաշտերը նույնն են, ինչ 2024-2025 թթ. տարբերակներում
            CollectionAssert.AreEquivalent(new[]
            {
                "seq", "crn", "returnTicketId", "cashAmountForReturn", "cardAmountForReturn",
                "prePaymentAmountForReturn", "eMarks", "returnItemList"
            }, request.Keys.ToArray());

            var json = EcrJsonConverters.SerializeObect(new PrintReturnReceiptRequestModel(1, "1", 1) { rrn = "123456789012", terminalId = "12345678" });
            StringAssert.Contains(json, "\"rrn\":\"123456789012\"");
            StringAssert.Contains(json, "\"terminalId\":\"12345678\"");
        }

        [TestMethod]
        public void WrongPartialReturn_IsNotSentToTheEcr()
        {
            Assert.IsNull(PrintReturn(Items(5), new EcrPaid { PaidAmount = 1500 }));
            Assert.AreEqual(Codes.EcrRequestException, _result.Code);
            Assert.AreEqual(1, _messages.Count);
            Assert.AreEqual(0, _ecr.Codes.Count(c => c == Return));
        }

        [TestMethod]
        public void RejectedReturn_IsLogged_OnlyWhenTheLogIsEnabled()
        {
            _ecr.ErrorCode = (int)Codes.SIMPLE_RECEIPT_NOT_ALLOWED;
            var ticket = new ReturnReceiptResponseModel
            {
                rseq = 7,
                card = "900",
                totals = new[] { new TotalModel { rpid = "1", gn = "Հաց", qty = "3", p = "400", tt = "900" } }
            };
            var path = Path.Combine(Path.GetTempPath(), "ecr_test_" + Guid.NewGuid().ToString("N") + ".log");
            try
            {
                _ecr.Mode = FakeEcrMode.Error;
                Assert.IsNull(PrintReturn(Items(1), new EcrPaid { PaidAmountCard = 300 }, null, ticket));
                Assert.IsFalse(File.Exists(path));

                EcrLogger.Enable(path);
                Assert.IsNull(PrintReturn(Items(1), new EcrPaid { PaidAmountCard = 300 }, null, ticket));
                var log = File.ReadAllText(path);
                StringAssert.Contains(log, "410");
                StringAssert.Contains(log, "\"returnTicketId\":7");
                StringAssert.Contains(log, "\"cardAmountForReturn\":300.0");
                StringAssert.Contains(log, "\"returnItemList\":[{\"rpid\":1,\"quantity\":1.0}]");
                StringAssert.Contains(log, "\"tt\":\"900\"");
                Assert.IsFalse(log.Contains(FakeEcr.Password), "password");

                // Հաջող վերադարձը լոգում ոչինչ չի ավելացնում
                _ecr.Mode = FakeEcrMode.Ok;
                Assert.IsNotNull(PrintReturn(Items(1), new EcrPaid { PaidAmountCard = 300 }, null, ticket));
                Assert.AreEqual(log, File.ReadAllText(path));
            }
            finally
            {
                EcrLogger.Disable();
                File.Delete(path);
            }
        }

        [TestMethod]
        public void PrepaymentReturn_SendsAmountsWithoutItems()
        {
            _ecr.Bodies[GetReceipt] = PrepaymentTicket;
            Assert.IsNotNull(PrintPrepaymentReturn(400, null));
            var request = _ecr.Requests(Return).Single();
            AreEqual(7, request, "returnTicketId");
            AreEqual(400, request, "cashAmountForReturn");
            AreEqual(0, request, "cardAmountForReturn");
            IsNull(request, "returnItemList");

            Assert.IsNull(PrintPrepaymentReturn(1500, null), "more than paid");
            Assert.AreEqual(1, _ecr.Codes.Count(c => c == Return));
        }
    }

    /// <summary>
    /// SharedAssemblyInfo.cs. AssemblyVersion-ը և AssemblyFileVersion-ը միշտ պետք է համընկնեն
    /// </summary>
    [TestClass]
    public class VersionTests
    {
        [TestMethod]
        public void AssemblyVersion_And_FileVersion_AreTheSame()
        {
            var library = typeof(EcrAdapterBase).Assembly;
            var service = typeof(ECR.Services.Server.SocketServer).Assembly;
            foreach (var assembly in new[] { library, service })
            {
                var file = FileVersionInfo.GetVersionInfo(assembly.Location).FileVersion;
                Assert.AreEqual(assembly.GetName().Version, Version.Parse(file), assembly.GetName().Name);
            }
            Assert.AreEqual(library.GetName().Version, service.GetName().Version);
        }
    }
}
