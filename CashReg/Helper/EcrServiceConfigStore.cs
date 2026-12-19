using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace CashReg.Helper
{
    /// <summary>
    /// ՀԴՄ ծառայության կոնֆիգի միակ պահոցը։
    /// Հասցեն կախված չէ Windows օգտվողից, ուստի EsMarket-ը (գրում է) և
    /// ECR ծառայությունը (կարդում է) աշխատում են նույն ֆայլի հետ։
    /// </summary>
    public static class EcrServiceConfigStore
    {
        private const string EsMarketAppName = "EsMarket";
        private const string EcrServiceFolderName = "EcrService";
        private const string ConfigFileName = "EcrS_0.conf";

        /// <summary>
        /// C:\ProgramData\EsMarket\EcrService
        /// </summary>
        public static string FolderPath
        {
            get
            {
                return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), EsMarketAppName), EcrServiceFolderName);
            }
        }

        /// <summary>
        /// C:\ProgramData\EsMarket\EcrService\EcrS_0.conf
        /// </summary>
        public static string FilePath
        {
            get { return Path.Combine(FolderPath, ConfigFileName); }
        }

        /// <summary>
        /// Կարդում է կոնֆիգը միայն կարդալու ռեժիմով։
        /// Ֆայլը չկա կամ անվավեր է՝ վերադարձնում է նոր (դատարկ) օբյեկտ, exception չի նետում։
        /// </summary>
        public static T Read<T>(Action<Exception> errorCallback = null) where T : new()
        {
            var path = FilePath;
            try
            {
                if (!File.Exists(path)) return new T();
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var serializer = new XmlSerializer(typeof(T));
                    var config = serializer.Deserialize(stream);
                    return config is T ? (T)config : new T();
                }
            }
            catch (Exception ex)
            {
                if (errorCallback != null) errorCallback(ex);
                return new T();
            }
        }

        /// <summary>
        /// Գրում է կոնֆիգը ատոմար՝ նախ ժամանակավոր ֆայլ, հետո փոխարինում։
        /// Կարդացողը երբեք կիսատ ֆայլ չի տեսնի։
        /// </summary>
        public static bool Write<T>(T config, Action<Exception> errorCallback = null)
        {
            var path = FilePath;
            var tempPath = path + ".tmp";
            try
            {
                Directory.CreateDirectory(FolderPath);
                using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var serializer = new XmlSerializer(typeof(T));
                    serializer.Serialize(stream, config);
                }
                if (File.Exists(path))
                {
                    File.Replace(tempPath, path, null, true);
                }
                else
                {
                    File.Move(tempPath, path);
                }
                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                }
                catch (Exception)
                {
                    // ժամանակավոր ֆայլի ջնջման սխալը կարևոր չէ
                }
                if (errorCallback != null) errorCallback(ex);
                return false;
            }
        }

        #region Secrets (DPAPI LocalMachine)

        /// <summary>
        /// Գաղտնագրված արժեքի նախածանցը։ Առանց նախածանցի արժեքը համարվում է բաց տեքստ (հին ֆայլեր)։
        /// </summary>
        public const string SecretPrefix = "dpapi:";

        private static readonly byte[] SecretEntropy = Encoding.UTF8.GetBytes("EsMarket.EcrService.Secret.v1");

        /// <summary>
        /// Գաղտնագրում է արժեքը Windows DPAPI-ով (LocalMachine). գաղտնազերծվում է միայն նույն համակարգչում։
        /// Վերադարձնում է "dpapi:" + Base64։ null/դատարկ կամ արդեն գաղտնագրված արժեքը վերադարձնում է ինչպես կա։
        /// Սխալի դեպքում՝ errorCallback և null։
        /// </summary>
        public static string ProtectSecret(string value, Action<Exception> errorCallback = null)
        {
            if (string.IsNullOrEmpty(value) || IsProtected(value)) return value;
            try
            {
                var data = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), SecretEntropy, DataProtectionScope.LocalMachine);
                return SecretPrefix + Convert.ToBase64String(data);
            }
            catch (Exception ex)
            {
                if (errorCallback != null) errorCallback(ex);
                return null;
            }
        }

        /// <summary>
        /// Գաղտնազերծում է ProtectSecret-ով ստացված արժեքը։
        /// Առանց "dpapi:" նախածանցի արժեքը (բաց տեքստ) վերադարձնում է ինչպես կա։
        /// Սխալի դեպքում (օր.՝ ֆայլը այլ համակարգչից է)՝ errorCallback և null։
        /// </summary>
        public static string UnprotectSecret(string value, Action<Exception> errorCallback = null)
        {
            if (!IsProtected(value)) return value;
            try
            {
                var data = Convert.FromBase64String(value.Substring(SecretPrefix.Length));
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(data, SecretEntropy, DataProtectionScope.LocalMachine));
            }
            catch (Exception ex)
            {
                if (errorCallback != null) errorCallback(ex);
                return null;
            }
        }

        /// <summary>
        /// true, եթե արժեքը գաղտնագրված է ProtectSecret-ով
        /// </summary>
        public static bool IsProtected(string value)
        {
            return value != null && value.StartsWith(SecretPrefix, StringComparison.Ordinal);
        }

        #endregion Secrets (DPAPI LocalMachine)
    }
}
