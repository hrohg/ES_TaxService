using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Office.Interop.Excel;
using TaxServiceInvoices.Helper;
using TaxServiceInvoices.Models;
using Constants = TaxServiceInvoices.Helper.Constants;

namespace TaxServiceInvoices.Managers
{
    public class ExcelImportManager
    {
        private const string ExcelFileExtensions = "Excel files(*.xls *.xlsx *.xlsm)|*.xls;*.xlsm;*.xlsx|Excel with macros|*.xlsm|Excel 97-2003 file|*.xls";
        public static Tuple<InvoiceModel, List<InvoiceItemsModel>> ImportSaleInvoice(string filePath = null,  bool addVAT = true)
        {
            var file = !string.IsNullOrEmpty(filePath)? filePath: FileManager.OpenExcelFile(ExcelFileExtensions, "Excel ֆայլի բեռնում");
            if (file == null) return null;
            using (var xlApp = new ExcelDataContent(file))
            {
                var xlWSh = xlApp.GetWorksheet();
                if (xlWSh == null) return null;
                var invoice = new InvoiceModel();
                var invoiceItems = new List<InvoiceItemsModel>();
                try
                {
                    xlWSh.Activate();
                    invoice.ProviderName = xlWSh.Cells[1, 3].Text;
                    invoice.RecipientName = xlWSh.Cells[5, 6].Text;
                    invoice.InvoiceNumber = xlWSh.Cells[2, 7].Text;
                    invoice.CreateDate = HgConvert.ToDateTime(xlWSh.Cells[7, 5].Text);
                    var nextRowIndex = 16;

                    var nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    while (!string.IsNullOrEmpty(nextCode))
                    {
                        var invoiceItem = new InvoiceItemsModel();
                        invoiceItem.Code = xlWSh.Cells[nextRowIndex, 2].Text;
                        invoiceItem.HcdCs = null;
                        invoiceItem.Description = xlWSh.Cells[nextRowIndex, 3].Text;
                        invoiceItem.Mu = xlWSh.Cells[nextRowIndex, 4].Text;
                        invoiceItem.Quantity = ReadDecimal(xlWSh, nextRowIndex, 5);
                        invoiceItem.Price = ReadDecimal(xlWSh, nextRowIndex, 6);
                        invoiceItem.Price += addVAT ? invoiceItem.Price * 20 / 100 : 0;
                        invoiceItem.HcdCs = xlWSh.Cells[nextRowIndex, 8].Text;
                        invoiceItem.Note = xlWSh.Cells[nextRowIndex, 8].Text;
                        invoiceItems.Add(invoiceItem);
                        nextRowIndex++;
                        nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    }
                    xlApp.GetWorkbook().Close(false);
                    invoice.Summ = invoiceItems.Sum(s => s.Price * s.Quantity);
                    return new Tuple<InvoiceModel, List<InvoiceItemsModel>>(invoice, invoiceItems);
                }
                catch (Exception)
                {
                    return null;
                }
                finally
                {
                    xlApp.Dispose();
                }
            }
        }
        public static InvoiceModel GetInvoice(string path, bool addVAT = true)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }
            using (var xlApp = new ExcelDataContent(path))
            {
                var xlWSh = xlApp.GetWorksheet();
                if (xlWSh == null) return null;
                var invoice = new InvoiceModel();
                var invoiceItems = new List<InvoiceItemsModel>();
                try
                {
                    xlWSh.Activate();
                    invoice.CreateDate = HgConvert.ToDateTime(xlWSh.Cells[7, 5].Text);
                    invoice.SupplierInfo.Taxpayer = new Taxpayer
                    {
                        Name = invoice.ProviderName = xlWSh.Cells[1, 3].Text,
                        Address = invoice.ProviderAddress = xlWSh.Cells[2, 3].Text,
                        TIN = xlWSh.Cells[3, 3].Text
                    };
                    invoice.SupplierInfo.SupplyLocation = invoice.ProviderAddress = xlWSh.Cells[5, 3].Text;
                    invoice.SupplierInfo.ConveyLocation = invoice.ProviderAddress = xlWSh.Cells[10, 3].Text;
                    invoice.SupplierInfo.ConveyMethod = invoice.ProviderAddress = xlWSh.Cells[11, 3].Text;
                    invoice.GeneralInfo.DeliveryDate = HgConvert.ToDateTime(invoice.ProviderName = xlWSh.Cells[10, 5].Text);
                    invoice.RecipientName = xlWSh.Cells[5, 3].Text;
                    invoice.InvoiceNumber = xlWSh.Cells[2, 7].Text;

                    var nextRowIndex = 16;

                    var nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    while (!string.IsNullOrEmpty(nextCode))
                    {
                        var invoiceItem = new InvoiceItemsModel();
                        invoiceItem.Code = xlWSh.Cells[nextRowIndex, 2].Text;
                        invoiceItem.Description = xlWSh.Cells[nextRowIndex, 3].Text;
                        invoiceItem.Mu = xlWSh.Cells[nextRowIndex, 4].Text;
                        invoiceItem.Quantity = ReadDecimal(xlWSh, nextRowIndex, 5);
                        invoiceItem.Price = ReadDecimal(xlWSh, nextRowIndex, 6);
                        invoiceItem.Price += addVAT ? invoiceItem.Price * 20 / 100 : 0;
                        invoiceItem.Note = xlWSh.Cells[nextRowIndex, 8].Text;
                        invoiceItems.Add(invoiceItem);
                        nextRowIndex++;
                        nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    }
                    xlApp.GetWorkbook().Close(false);
                    invoice.Summ = invoiceItems.Sum(s => s.Price * s.Quantity);
                    invoice.InvoiceItems = invoiceItems;
                    return invoice;
                }
                catch (Exception)
                {
                    return null;
                }
                finally
                {
                    xlApp.Dispose();
                }
            }
        }
        public static AccountingDocument GetTaxServiceInvoice(string path, bool addVAT = true)
        {
            return GetTaxServiceInvoice(path, addVAT, null);
        }
        /// <summary>
        /// Կարդում է հարկային փաստաթուղթը Excel ֆայլից
        /// </summary>
        /// <param name="path">Excel ֆայլը</param>
        /// <param name="addVAT">Գներին ավելացնել 20% ԱԱՀ</param>
        /// <param name="errorCallback">Ստանում է ձախողման պատճառը, կարող է լինել null</param>
        /// <returns>Փաստաթուղթը կամ null՝ սխալի դեպքում</returns>
        public static AccountingDocument GetTaxServiceInvoice(string path, bool addVAT, Action<string> errorCallback)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                Report(errorCallback, "Excel ֆայլը չի գտնվել: " + path);
                return null;
            }
            using (var xlApp = new ExcelDataContent(path))
            {
                var xlWSh = xlApp.GetWorksheet();
                if (xlWSh == null)
                {
                    Report(errorCallback, "Excel ֆայլը չի բացվել: " + xlApp.Error);
                    return null;
                }
                var invoice = new AccountingDocument((int)Constants.AccountingDocumentType.TexapoxmanAccountingDocument);
                var invoiceItems = new List<GoodInfos>();
                try
                {
                    xlWSh.Activate();
                    invoice.CreateDate = HgConvert.ToDateTime(xlWSh.Cells[7, 5].Text);
                    invoice.SupplierInfo.Taxpayer = new Taxpayer
                    {
                        Name = xlWSh.Cells[1, 3].Text,
                        Address = xlWSh.Cells[2, 3].Text,
                        TIN = xlWSh.Cells[3, 3].Text
                    };
                    invoice.SupplierInfo.SupplyLocation = xlWSh.Cells[5, 3].Text;
                    invoice.SupplierInfo.ConveyLocation = xlWSh.Cells[10, 3].Text;
                    invoice.SupplierInfo.ConveyMethod = xlWSh.Cells[11, 3].Text;
                    invoice.GeneralInfo.DeliveryDate = ReadDeliveryDate(xlWSh.Cells[11, 5].Text);

                    var nextRowIndex = 16;

                    var nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    while (!string.IsNullOrEmpty(nextCode))
                    {
                        var invoiceItem = new GoodInfos();
                        invoiceItem.Code = xlWSh.Cells[nextRowIndex, 2].Text;
                        invoiceItem.Description = xlWSh.Cells[nextRowIndex, 3].Text;
                        invoiceItem.Unit = xlWSh.Cells[nextRowIndex, 4].Text;
                        invoiceItem.Amount = ReadDecimal(xlWSh, nextRowIndex, 5);
                        invoiceItem.Price = ReadDecimal(xlWSh, nextRowIndex, 6);
                        invoiceItem.Price += addVAT ? invoiceItem.Price * 20 / 100 : 0;
                        invoiceItem.PricePerUnit = invoiceItem.Price;
                        invoiceItem.Note = xlWSh.Cells[nextRowIndex, 8].Text;
                        invoiceItems.Add(invoiceItem);
                        nextRowIndex++;
                        nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    }
                    xlApp.GetWorkbook().Close(false);
                    invoice.Total = invoiceItems.Sum(s => s.TotalPrice);
                    invoice.GoodsInfo = invoiceItems;
                    return invoice;
                }
                catch (Exception ex)
                {
                    Report(errorCallback, "Excel ֆայլի տվյալները չեն կարդացվել: " + ex.Message);
                    return null;
                }
                finally
                {
                    xlApp.Dispose();
                }
            }
        }

        public static string GetDataFormExcel(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }
            using (var xlApp = new ExcelDataContent(path))
            {
                var xlWSh = xlApp.GetWorksheet();
                if (xlWSh == null) return null;

                try
                {
                    xlWSh.Activate();
                    //var invoice = new AccountingDocument((int)Constants.AccountingDocumentType.TexapoxmanAccountingDocument);
                    //var invoiceItems = new ObservableCollection<Good>();
                    //invoice.CreateDate = HgConvert.ToDateTime(xlWSh.Cells[7, 5].Text);
                    //invoice.SupplierInfo.Taxpayer = new Taxpayer
                    //{
                    //    Name = xlWSh.Cells[1, 3].Text,
                    //    Address = xlWSh.Cells[2, 3].Text,
                    //    TIN = xlWSh.Cells[3, 3].Text
                    //};
                    //invoice.SupplierInfo.SupplyLocation = xlWSh.Cells[5, 3].Text;
                    //invoice.SupplierInfo.ConveyLocation = xlWSh.Cells[10, 3].Text;
                    //invoice.SupplierInfo.ConveyMethod = xlWSh.Cells[11, 3].Text;
                    //invoice.GeneralInfo.DeliveryDate = string.IsNullOrEmpty(xlWSh.Cells[11, 5].Text)?DateTime.Today: HgConvert.ToDateTime(xlWSh.Cells[11, 5].Text);

                    //var nextRowIndex = 16;

                    //var nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    //while (!string.IsNullOrEmpty(nextCode))
                    //{
                    //    var invoiceItem = new Good();
                    //    invoiceItem.Code = xlWSh.Cells[nextRowIndex, 2].Text;
                    //    invoiceItem.Description = xlWSh.Cells[nextRowIndex, 3].Text;
                    //    invoiceItem.Unit = xlWSh.Cells[nextRowIndex, 4].Text;
                    //    invoiceItem.Amount = HgConvert.ToDecimal(xlWSh.Cells[nextRowIndex, 5].Text);
                    //    invoiceItem.Price = HgConvert.ToDecimal(xlWSh.Cells[nextRowIndex, 6].Text);

                    //    invoiceItem.PricePerUnit = invoiceItem.Price;
                    //    invoiceItem.Note = xlWSh.Cells[nextRowIndex, 8].Text;
                    //    invoiceItems.Add(invoiceItem);
                    //    nextRowIndex++;
                    //    nextCode = xlWSh.Cells[nextRowIndex, 2].Text;
                    //}
                    //invoice.Total = invoiceItems.Sum(s => s.TotalPrice);
                    //invoice.GoodsInfo = invoiceItems;
                    var text = xlWSh.Cells[29, 5].Text;
                    xlApp.GetWorkbook().Close(false);

                    return text;
                }
                catch (Exception)
                {
                    return null;
                }
                finally
                {
                    xlApp.Dispose();
                }
            }
        }

        public static bool ConvertExcelDataToAsciiCode(string path)
        {
            return ConvertExcelDataToAsciiCode(path, null);
        }
        public static bool ConvertExcelDataToAsciiCode(string path, Action<string> errorCallback)
        {
            return ConvertCells(path, new ConvertManager().ConvertUnicodeStringToAsciiCode, errorCallback);
        }
        public static bool ConvertExcelDataToUnicodeFromAscii(string path, bool isCode=false)
        {
            return ConvertExcelDataToUnicodeFromAscii(path, isCode, null);
        }
        public static bool ConvertExcelDataToUnicodeFromAscii(string path, bool isCode, Action<string> errorCallback)
        {
            var converter = new ConvertManager();
            return ConvertCells(path, isCode ? (Func<string, string>)converter.ConvertAsciiCodeToString : converter.ConvertAsciiToUnicode, errorCallback);
        }
        public static bool ConvertExcelDataToUnicodeFromAsciiCode(string path)
        {
            return ConvertExcelDataToUnicodeFromAscii(path, true, null);
        }

        /// <summary>
        /// Ակտիվ էջի տեքստերը փոխարկում է նոր էջում և պահպանում ֆայլը։
        /// Սխալի դեպքում ֆայլը չի պահպանվում, իսկ պատճառն ուղարկվում է errorCallback-ով
        /// </summary>
        private static bool ConvertCells(string path, Func<string, string> convert, Action<string> errorCallback)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                Report(errorCallback, "Excel ֆայլը չի գտնվել: " + path);
                return false;
            }
            using (var xlApp = new ExcelDataContent(path))
            {
                var xlWb = xlApp.GetWorkbook();
                if (xlWb == null)
                {
                    Report(errorCallback, "Excel ֆայլը չի բացվել: " + xlApp.Error);
                    return false;
                }
                try
                {
                    if (xlWb.ReadOnly) throw new IOException("ֆայլը բացված է միայն կարդալու համար");
                    var xlWSh = xlWb.ActiveSheet;
                    if (xlWSh == null) throw new InvalidOperationException("ակտիվ էջ չկա");
                    Worksheet xlWShExported = xlWb.Worksheets.Add(After: xlWSh);
                    xlWSh.Activate();
                    var range = xlWSh.UsedRange;
                    for (int r = 1; r <= range.Rows.Count; r++)
                    {
                        for (int c = 1; c <= range.Columns.Count; c++)
                        {
                            object value = ((Range)xlWSh.Cells[r, c]).Value2;
                            if (value == null) continue;
                            var text = value as string;
                            ((Range)xlWShExported.Cells[r, c]).Value = text != null ? convert(text) : value;
                        }
                    }
                    xlWb.Close(true);
                    return true;
                }
                catch (Exception ex)
                {
                    // Dispose-ը ֆայլը փակում է առանց պահպանելու
                    Report(errorCallback, "Excel ֆայլի փոխարկումը ձախողվել է: " + ex.Message);
                    return false;
                }
            }
        }

        private static decimal ReadDecimal(Worksheet sheet, int row, int column)
        {
            string text = ((Range)sheet.Cells[row, column]).Text;
            try
            {
                return HgConvert.ToDecimal(text);
            }
            catch (FormatException ex)
            {
                throw new FormatException(string.Format("տող {0}, սյունակ {1}: {2}", row, column, ex.Message));
            }
        }

        /// <summary>
        /// Մատակարարման ամսաթիվը. դատարկը՝ այսօր, չկարդացվողը՝ սխալ (այլապես փաստաթղթում կհայտնվեր 0001-01-01)
        /// </summary>
        public static DateTime ReadDeliveryDate(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return DateTime.Today;
            var date = HgConvert.ToDateTime(text);
            if (date == DateTime.MinValue) throw new FormatException(string.Format("մատակարարման ամսաթիվը (E11) սխալ է՝ «{0}»", text));
            return date;
        }

        private static void Report(Action<string> errorCallback, string message)
        {
            if (errorCallback != null) errorCallback(message);
        }

    }
}
