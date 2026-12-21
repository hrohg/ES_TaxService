using System;
using System.Linq;
using System.Text;
using CashReg.Helper;

namespace CashReg.Models
{
    /// <summary>
    /// ՀԴՄ-ի պատասխանը. 11 բայթանոց գլխագիր (արձանագրության և ծրագրի տարբերակներ, պատասխանի կոդ, երկարություն, պահուստ)
    /// և 3DES-ով կոդավորված JSON մարմին
    /// </summary>
    public class EcrResponseModel : RequestBase
    {
        #region private properties

        private byte[] _key;
        private byte[] _protocolVersion = new byte[2];
        private byte[] _softwareVersion = new byte[3];
        private byte[] _responseCode = new byte[2];
        private byte[] _responseLength = new byte[2];
        private byte[] _responseReserve = new byte[2];
        private byte[] _responseBegin;
        private byte[] _response;
        #endregion

        #region public properties
        /// <summary>
        /// Արձանագրության տարբերակը գլխագրից («մեծ.փոքր»)
        /// </summary>
        public string ProtocolVersion { get { return _protocolVersion[0] + "." + _protocolVersion[1]; } }
        /// <summary>
        /// ՀԴՄ-ի ծրագրի տարբերակը գլխագրից («x.y.z»)
        /// </summary>
        public string SoftwareVersion { get { return _softwareVersion[0] + "." + _softwareVersion[1] + "." + _softwareVersion[2]; } }
        /// <summary>
        /// Պատասխանի կոդը գլխագրից (big-endian), գլխագրի բացակայության դեպքում՝ ResponseIsNull
        /// </summary>
        public EcrResponse.ResponseCodes ResponseCode { get { return _responseCode != null ? (EcrResponse.ResponseCodes)EcrConvert.BeByteToInt16(_responseCode) : EcrResponse.ResponseCodes.ResponseIsNull; } }
        /// <summary>
        /// Պատասխանի մարմնի երկարությունը բայթերով (big-endian)
        /// </summary>
        public long ResponseLength { get { return EcrConvert.BeByteToUInt16(_responseLength); } }
        #endregion
        /// <summary>
        /// Ստեղծում է դատարկ պատասխան՝ մարմինը վերծանելու բանալիով
        /// </summary>
        /// <param name="key">Սեսիայի կամ գաղտնաբառի բանալին</param>
        public EcrResponseModel(byte[] key): base(key)
        {
            _key = key;
        }
        /// <summary>
        /// Ստեղծում է պատասխանը ստացված 11 բայթանոց գլխագրից
        /// </summary>
        /// <param name="response">Պատասխանի գլխագիրը (11 բայթ) կամ null</param>
        /// <param name="key">Մարմինը վերծանելու բանալին</param>
        public EcrResponseModel(byte[] response, byte[] key): this(key)
        {
            if(response==null) return;
            _responseBegin = response;
            _key = key;
            _protocolVersion = response.Take(2).ToArray();
            _softwareVersion = response.Skip(2).Take(3).ToArray();
            _responseCode = response.Skip(5).Take(2).ToArray();
            _responseLength = response.Skip(7).Take(2).ToArray();
            _responseReserve = response.Skip(9).Take(2).ToArray();
        }
        /// <summary>
        /// Վերադարձնում է 11 բայթանոց զրոյական գլխագիր։ responseCode-ը չի օգտագործվում (մեթոդն ավարտված չէ)
        /// </summary>
        /// <param name="responseCode">Չի օգտագործվում</param>
        public byte[] GenerateResponse(short responseCode)
        {
            var response = new byte[11];

            return response;
        }
        /// <summary>
        /// Ստացված գլխագրի բայթերը տասական տեսքով՝ «-»-ով բաժանված (սխալների տեքստի համար)
        /// </summary>
        public string GetResponseString
        {
            get
            {
                string responseString = _responseBegin.Aggregate<byte, string>(null, (current, t) => current + (t + "-"));
                return responseString.Substring(0, responseString.Length - 1);
            }
        }
        /// <summary>
        /// Ստացված գլխագրի բայթերը hex տեսքով
        /// </summary>
        public string GetResponseHexString
        {
            get
            {
                return string.Format("{0:##-##-##}", EcrConvert.ByteArrayToString(_responseBegin));
            }
        }
        /// <summary>
        /// Ստացված գլխագրի բայթերը hex տեսքով՝ առանց բաժանիչի
        /// </summary>
        public string ResponseBeginToHex { get { return string.Concat(_responseBegin.Select(b => b.ToString("X2")).ToArray()); } }
        /// <summary>
        /// Վերծանված մարմնի բայթերը տասական տեսքով՝ «-»-ով բաժանված, մարմնի բացակայության դեպքում՝ դատարկ տող
        /// </summary>
        public string ResponseToHex
        {
            get
            {
                string hex = string.Empty;
                if (_response == null) return string.Empty;
                foreach (var responce in _response)
                {
                    hex = string.Format("{0}{1}{2}", hex, !string.IsNullOrEmpty(hex) ? "-" : "", responce);
                }
                return hex;
            }
        }

        #region methods

        /// <summary>
        /// Պատասխանի մարմինը. set-ը ստանում է կոդավորված բայթերը և պահում վերծանված (3DES) տեսքով
        /// </summary>
        public byte[] Response
        {
            get { return _response; }
            set
            {
                _response = Encryption.DecryptBytes3Des(value, _key);
            }
        }
        /// <summary>
        /// Վերծանված մարմինը JSON-ից վերածում է T տիպի օբյեկտի։
        /// Սխալի դեպքում հաղորդում է EcrResponse.OnException-ով և նետում Exception՝ մարմնի տեքստով
        /// </summary>
        /// <typeparam name="T">Պատասխանի մոդելի տիպը</typeparam>
        public T GetResponse<T>()
        {
            try
            {
                return EcrJsonConverters.DeserializeObect<T>(Response);
            }
            catch (Exception ex)
            {
                var message = string.Format("JavaScriptSerializer deserialize exception:{0} responce:{1}", ex.Message, EcrConverter.ConvertByteArrayToString(Response));
                EcrResponse.OnException(message);
                throw new Exception(message);
            }
        }

        /// <summary>
        /// Վերծանված մարմինը որպես UTF-8 տեքստ (JSON) կամ null
        /// </summary>
        public Object GetResponseJson
        {
            get
            {
                return _response == null ? null : Encoding.UTF8.GetString(_response);
            }

        }
        /// <summary>
        /// Պատասխանի կոդի նկարագրությունը
        /// </summary>
        public string GetResponseDescription { get { return EcrResponse.GetExceptionDescription(ResponseCode); } }
        /// <summary>
        /// true, եթե պատասխանի կոդը Ok է, և մարմինը դատարկ չէ (պետք է կարդալ ResponseLength բայթ)
        /// </summary>
        public bool HasResponse { get { return ResponseCode == EcrResponse.ResponseCodes.Ok && ResponseLength > 0; } }
        /// <summary>
        /// Պատասխանի գլխագիրը. set-ը վերծանում է այն (3DES) և կարդում գլխագրի դաշտերը
        /// </summary>
        public byte[] ResponseBegin
        {
            get
            {
                return _responseBegin;
            }
            set
            {
                _responseBegin = Encryption.DecryptBytes3Des(value, _key);
                _protocolVersion = _responseBegin.Take(2).ToArray();
                _softwareVersion = _responseBegin.Skip(2).Take(3).ToArray();
                _responseCode = _responseBegin.Skip(5).Take(2).ToArray();
                _responseLength = _responseBegin.Skip(7).Take(2).ToArray();
                _responseReserve = _responseBegin.Skip(9).Take(2).ToArray();
            }
        }

        #endregion
    }
}
