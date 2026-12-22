using System;
using System.Linq;
using Microsoft.Office.Interop.Excel;

namespace TaxServiceInvoices
{
    public class ExcelDataContent : IDisposable
    {
        #region Properties and variables
        private Application _xlsApp;
        private Workbook _xlsWorkbook;
        private Worksheet _xlsWorksheet;
        /// <summary>
        /// Ֆայլը բացելու սխալը կամ null
        /// </summary>
        public string Error { get; private set; }

        public ExcelDataContent()
        {
            _xlsApp = new Application();
        }

        public ExcelDataContent(string filePath)
        {
            _xlsApp = new Application();
            try
            {
                if (_xlsWorkbook == null && System.IO.File.Exists(filePath))
                {
                    _xlsWorkbook = _xlsApp.Workbooks.Open(filePath);
                    _xlsWorksheet = _xlsWorkbook.Worksheets.Cast<Worksheet>().FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Error = ex.Message;
            }
        }
        public ExcelDataContent(string filePath, string workSheet)
        {
            _xlsApp = new Application();
            _xlsWorkbook = _xlsApp.Workbooks.Open(filePath);
            _xlsWorksheet = _xlsWorkbook.Worksheets.Cast<Worksheet>().FirstOrDefault(s => s.Name == workSheet);
        }

        public void Dispose()
        {
            try
            {
                if (_xlsWorkbook != null) _xlsWorkbook.Close(false);
            }
            catch (Exception)
            {
                // Ֆայլն արդեն փակված է
            }
            try
            {
                // Առանձին, որ Excel-ը փակվի նաև այն դեպքում, երբ ֆայլը չի բացվել կամ արդեն փակված է
                if (_xlsApp != null) _xlsApp.Quit();
            }
            catch (Exception)
            {
                // Excel-ն արդեն փակված է
            }
            _xlsWorksheet = null;
            _xlsWorkbook = null;
            _xlsApp = null;
        }
        #endregion

        #region Methods
        public Application GetXlsApplication()
        {
            return _xlsApp;
        }
        public Workbook GetWorkbook()
        {
            return _xlsWorkbook;
        }
        public Workbook GetWorkbook(string filePath)
        {
            return System.IO.File.Exists(filePath) ? _xlsApp.Workbooks.Open(filePath) : _xlsWorkbook;
        }

        public Worksheet GetWorksheet()
        {
            return _xlsWorksheet;
        }
        public Worksheet GetWorksheet(string worksheet)
        {
            return (_xlsWorkbook != null && string.IsNullOrEmpty(worksheet)) ? _xlsWorkbook.Worksheets.Cast<Worksheet>().FirstOrDefault(s => s.Name == worksheet) : _xlsWorksheet;
        }

        #endregion


    }
}
