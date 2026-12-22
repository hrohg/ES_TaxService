using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TaxServiceInvoices.Helper;
using TaxServiceInvoices.Managers;
using TaxServiceInvoices.Models;

namespace CashReg.Tests
{
    /// <summary>
    /// ExcelManager-ի այն մասը, որի համար Excel պետք չէ. թվեր, ամսաթվեր և ձախողման պատճառի հաղորդում
    /// </summary>
    [TestClass]
    public class ExcelManagerTests
    {
        private static void InCulture(string name, Action check)
        {
            var original = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(name, false);
                check();
            }
            finally { Thread.CurrentThread.CurrentCulture = original; }
        }

        private static void Rejects(Action action, string text)
        {
            try { action(); }
            catch (FormatException ex)
            {
                StringAssert.Contains(ex.Message, text);
                return;
            }
            Assert.Fail("FormatException expected: " + text);
        }

        [TestMethod]
        public void Decimals_DoNotDependOnTheLanguage()
        {
            foreach (var culture in new[] { "en-US", "ru-RU", "hy-AM", "de-DE" })
            {
                InCulture(culture, () =>
                {
                    Assert.AreEqual(12.5m, HgConvert.ToDecimal("12.5"), culture);
                    Assert.AreEqual(12.5m, HgConvert.ToDecimal("12,5"), culture);
                    Assert.AreEqual(-12.5m, HgConvert.ToDecimal("-12,5"), culture);
                    Assert.AreEqual(0.125m, HgConvert.ToDecimal("0,125"), culture);
                    Assert.AreEqual(1234.5m, HgConvert.ToDecimal("1,234.50"), culture);
                    Assert.AreEqual(1234.5m, HgConvert.ToDecimal("1.234,50"), culture);
                    Assert.AreEqual(1234.5m, HgConvert.ToDecimal("1\u00A0234,50"), culture);
                    Assert.AreEqual(1234567m, HgConvert.ToDecimal("1,234,567"), culture);
                    Assert.AreEqual(1500m, HgConvert.ToDecimal("1500"), culture);
                    Assert.AreEqual(0m, HgConvert.ToDecimal(" "), culture);
                    Assert.AreEqual(0m, HgConvert.ToDecimal(null), culture);
                    Assert.AreEqual(12.5m, HgConvert.ToDecimal(12.5), culture);
                    foreach (var text in new[] { "abc", "1.2.3", "####", "," })
                        Rejects(() => HgConvert.ToDecimal(text), text);
                });
            }
        }

        [TestMethod]
        public void AmbiguousDecimal_FollowsTheLanguage()
        {
            // «1,234»-ը en-US-ում հազար երկու հարյուր երեսունչորս է, ru-RU-ում՝ մեկ ամբողջ երկու հարյուր երեսունչորս հազարերորդական
            InCulture("en-US", () => Assert.AreEqual(1234m, HgConvert.ToDecimal("1,234")));
            InCulture("ru-RU", () => Assert.AreEqual(1.234m, HgConvert.ToDecimal("1,234")));
        }

        [TestMethod]
        public void DeliveryDate_IsNeverTheYearOne()
        {
            foreach (var culture in new[] { "en-US", "ru-RU", "hy-AM" })
            {
                InCulture(culture, () =>
                {
                    Assert.AreEqual(new DateTime(2026, 12, 22), ExcelImportManager.ReadDeliveryDate("22/12/2026"), culture);
                    Assert.AreEqual(new DateTime(2026, 12, 22), ExcelImportManager.ReadDeliveryDate("22.12.2026"), culture);
                    Assert.AreEqual(DateTime.Today, ExcelImportManager.ReadDeliveryDate(""), culture);
                    Rejects(() => ExcelImportManager.ReadDeliveryDate("abc"), "abc");
                });
            }
            InCulture("en-US", () => Assert.AreEqual(new DateTime(2026, 5, 12), ExcelImportManager.ReadDeliveryDate("5/12/2026")));
        }

        [TestMethod]
        public void Failures_AreReported()
        {
            var errors = new List<string>();
            var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");
            var invoices = new InvoiceManager { ErrorCallback = errors.Add };

            Assert.IsFalse(invoices.ExportInvoiceToXml(new AccountingDocument(1) { GoodsInfo = new List<GoodInfos>() }, missing));
            Assert.AreEqual(1, errors.Count);
            Assert.IsNull(invoices.GetTaxServiceInvoiceFromExcel(missing));
            Assert.AreEqual(2, errors.Count);
            Assert.IsFalse(ExcelImportManager.ConvertExcelDataToAsciiCode(missing, errors.Add));
            Assert.AreEqual(3, errors.Count);

            // Առանց callback-ի վարքը նախկինն է
            Assert.IsFalse(new InvoiceManager().ExportInvoiceToXml(null, missing));
            Assert.IsFalse(ExcelImportManager.ConvertExcelDataToAsciiCode(missing));
        }
    }
}
