using System;
using System.IO;

namespace CashReg.Helper
{
    /// <summary>
    /// Լոգ, որը լռելյայն անջատված է և միացվում է միայն դրսից՝ Enable-ով
    /// </summary>
    public static class EcrLogger
    {
        private static readonly object _lock = new object();
        private static string _logFilePath;

        /// <summary>
        /// true, եթե լոգը միացված է
        /// </summary>
        public static bool IsEnabled { get { return !string.IsNullOrWhiteSpace(_logFilePath); } }

        /// <summary>
        /// Միացնում է լոգը նշված ֆայլում
        /// </summary>
        public static void Enable(string logFilePath)
        {
            _logFilePath = logFilePath;
        }

        /// <summary>
        /// Անջատում է լոգը (լռելյայն վիճակը)
        /// </summary>
        public static void Disable()
        {
            _logFilePath = null;
        }

        /// <summary>
        /// Գրում է հաղորդագրությունը ֆայլում (ամսաթիվ և ժամ), եթե լոգը միացված է։ Ֆայլի սխալները անտեսվում են
        /// </summary>
        /// <param name="message">Հաղորդագրությունը</param>
        public static void Log(string message)
        {
            var path = _logFilePath;
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                lock (_lock)
                {
                    File.AppendAllText(path, string.Format("{0:yyyy-MM-dd HH:mm:ss} {1}{2}", DateTime.Now, message, Environment.NewLine));
                }
            }
            catch (Exception)
            {
                // Լոգի սխալը երբեք չպետք է խանգարի ՀԴՄ գործողությանը
            }
        }
    }
}
