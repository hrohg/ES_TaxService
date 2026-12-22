using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using TaxServiceInvoices.Helper;
using TaxServiceInvoices.Managers.ESL.Common.Helpers;
using TaxServiceInvoices.Models;

namespace TaxServiceInvoices.Managers
{
    public class InvoiceManager
    {
        /// <summary>
        /// Ստանում է ձախողման պատճառը, երբ մեթոդը վերադարձնում է false կամ null
        /// </summary>
        public Action<string> ErrorCallback { get; set; }

        public bool ConvertExcelToAccountingDocument()
        {
            var path = FileManager.OpenExcelFile();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) {return false;}
            var invocie = GetTaxServiceInvoiceFromExcel(path);
            if (invocie == null) { return false; }
            return ExportInvoiceToXml(invocie, string.Format(@"{0}\{1}.xml",Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path)));
        }
        public bool ConvertExcelToAccountingDocument(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) { return false; }
            var invocie = GetTaxServiceInvoiceFromExcel(path);
            if (invocie == null) { return false; }
            return ExportInvoiceToXml(invocie, string.Format(@"{0}\{1}.xml", Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path)));
        }
        public AccountingDocument GetTaxServiceInvoiceFromExcel(string path)
        {
            var invoice = ExcelImportManager.GetTaxServiceInvoice(path, true, ErrorCallback);
            return invoice;
        }
        public bool ExportInvoiceToXml(AccountingDocument invoice, string path)
        {
            var invoiceInXDoc = XmlManager.GetTaxServiceInvoice(invoice, ErrorCallback);
            if (invoiceInXDoc == null) { return false; }
            try
            {
                ConvertToXml(invoiceInXDoc).Save(path);
            }
            catch (Exception ex)
            {
                if (ErrorCallback != null) ErrorCallback("XML ֆայլը չի պահպանվել: " + ex.Message);
                return false;
            }
            return true;
        }
        public bool ExportInvoiceToXml(AccountingDocument invoice)
        {
            return XmlManager.GetTaxServiceInvoice(invoice, ErrorCallback) != null;
        }
        public XmlDocument ConvertToXml(XDocument xDocument)
        {
            var xmlDocument = new XmlDocument();
            using (var reader = xDocument.CreateReader())
            {
                xmlDocument.Load(reader);
            }

            var xDeclaration = xDocument.Declaration;
            if (xDeclaration != null)
            {
                var xmlDeclaration = xmlDocument.CreateXmlDeclaration(
                    xDeclaration.Version,
                    xDeclaration.Encoding,
                    xDeclaration.Standalone);

                xmlDocument.InsertBefore(xmlDeclaration, xmlDocument.FirstChild);
            }

            return xmlDocument;
        } 
    }
}
