using System;
using System.Globalization;
using System.Threading;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Managers;
using CashReg.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CashReg.Tests
{
    /// <summary>
    /// EcrConvert-ը չպետք է կախված լինի Windows-ի լեզվային կարգավորումներից
    /// </summary>
    [TestClass]
    public class EcrConvertTests
    {
        private static void InEveryCulture(Action check)
        {
            var original = Thread.CurrentThread.CurrentCulture;
            try
            {
                foreach (var name in new[] { "en-US", "hy-AM", "ru-RU", "de-DE", "ar-SA" })
                {
                    Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(name);
                    check();
                }
            }
            finally { Thread.CurrentThread.CurrentCulture = original; }
        }

        private static void Rejects(Action action)
        {
            try { action(); }
            catch (FormatException) { return; }
            Assert.Fail("FormatException expected, culture " + CultureInfo.CurrentCulture.Name);
        }

        [TestMethod]
        public void Numbers()
        {
            InEveryCulture(() =>
            {
                Assert.AreEqual(12.5, EcrConvert.ConvertToDouble("12.5"));
                Assert.AreEqual(12.5, EcrConvert.ConvertToDouble("12,5"));
                Assert.AreEqual(1234.56, EcrConvert.ConvertToDouble("1\u00A0234,56"));
                Assert.AreEqual(0.0, EcrConvert.ConvertToDouble(null));
                Assert.AreEqual(0.0, EcrConvert.ConvertToDouble(" "));
                Assert.AreEqual(-7, EcrConvert.ConvertToInt(" -7 "));
                Assert.AreEqual(0, EcrConvert.ConvertToInt(null));
                Rejects(() => EcrConvert.ConvertToDouble("1,234.56"));
                Rejects(() => EcrConvert.ConvertToInt("abc"));
            });
        }

        [TestMethod]
        public void Dates()
        {
            InEveryCulture(() =>
            {
                Assert.AreEqual(new DateTime(2026, 12, 22), EcrConvert.IntToDateTime(20261222));
                Rejects(() => EcrConvert.IntToDateTime(20261332));
            });
        }

        [TestMethod]
        public void UnixTime_IsTheSameForUtcAndLocal()
        {
            var utc = new DateTime(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc);
            const long expected = 1797926400;
            Assert.AreEqual(expected, EcrConvert.ConvertToUnixTime(utc));
            Assert.AreEqual(expected, EcrConvert.ConvertToUnixTime(utc.ToLocalTime()));
            Assert.AreEqual(expected * 1000, EcrConvert.ConvertDatetimeToUnixTimestamp(utc.ToLocalTime()));
            Assert.AreEqual(utc, EcrConvert.UnixTimeToDateTime(expected));
        }
    }

    /// <summary>
    /// Վերադարձի ստուգումները՝ մինչև ՀԴՄ-ին հարցում ուղարկելը
    /// </summary>
    [TestClass]
    public class ReturnValidationTests
    {
        // 3 հատ, ընդհանուր 900 (զեղչով). մեկի արժեքը 300 է, ոչ թե p-ի 400-ը
        private static ReturnReceiptResponseModel Ticket()
        {
            return new ReturnReceiptResponseModel
            {
                rseq = 7,
                cash = "500",
                card = "400",
                totals = new[] { new TotalModel { rpid = "1", gn = "Ապրանք", qty = "3", p = "400", tt = "900" } }
            };
        }

        private static bool Validate(double quantity, double cash, double card, int rpid = 1)
        {
            string error;
            var ok = ReturnReceiptManager.ValidateReturn(Ticket(), new IEcrReturnItem[] { new ReturnItem(rpid, quantity) },
                new EcrPaid { PaidAmount = cash, PaidAmountCard = card }, out error);
            Assert.AreEqual(ok, error == null);
            return ok;
        }

        [TestMethod]
        public void PartialReturn()
        {
            Assert.IsTrue(Validate(2, 200, 400), "discounted price");
            Assert.IsFalse(Validate(2, 400, 400), "price without the discount");
            Assert.IsFalse(Validate(4, 1200, 0), "more than was sold");
            Assert.IsFalse(Validate(0, 0, 0), "zero quantity");
            Assert.IsFalse(Validate(1, 400, -100), "negative amount");
            Assert.IsFalse(Validate(1, 300, 0, 9), "unknown line");
        }

        [TestMethod]
        public void ReturnedAmount_GoesToCardFirst()
        {
            var amounts = ReturnReceiptManager.SplitCardFirst(600, Ticket());
            Assert.AreEqual(400, amounts.Card);
            Assert.AreEqual(200, amounts.Cash);
            Assert.AreEqual(0, amounts.PrePayment);
        }

        [TestMethod]
        public void PrepaymentReturn()
        {
            string error;
            var ticket = new ReturnReceiptResponseModel { saleType = "3", cash = "1000", card = "0" };
            Assert.IsTrue(ReturnReceiptManager.ValidatePrepaymentReturn(ticket, 400, null, out error), error);
            Assert.IsTrue(ReturnReceiptManager.ValidatePrepaymentReturn(ticket, null, null, out error), "full return");
            Assert.IsFalse(ReturnReceiptManager.ValidatePrepaymentReturn(ticket, 1500, null, out error), "more than paid");
            Assert.IsFalse(ReturnReceiptManager.ValidatePrepaymentReturn(ticket, null, 100, out error), "nothing was paid by card");
            Assert.IsFalse(ReturnReceiptManager.ValidatePrepaymentReturn(Ticket(), 100, null, out error), "not a prepayment ticket");
        }
    }
}
