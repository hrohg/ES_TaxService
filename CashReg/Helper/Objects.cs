using CashReg.Enums;
using CashReg.Interfaces;
using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using TaxServiceInvoices.Helper;

namespace CashReg.Helper
{
    #region Objects

    /// <summary>
    /// Օպերատորի մուտքի պատասխանը (սեսիայի բանալի)
    /// </summary>
    public class Session
    {
        private string _key;
        /// <summary>
        /// Սեսիայի բանալին Base64 տեսքով
        /// </summary>
        public string key { get { return _key; } set { _key = value; } }
    }

    /// <summary>
    /// 4.6 Սարքի ամսաթվի և ժամի ստացման պատասխան
    /// </summary>
    public class EcrDateTime
    {
        /// <summary>
        /// Սարքի ամսաթիվը և ժամը (տեքստ, ինչպես ստացվել է ՀԴՄ-ից)
        /// </summary>
        public string dt { get; set; }
    }

    /// <summary>
    /// ՀԴՄ գանձապահ (օպերատոր)՝ համար և PIN կոդ
    /// </summary>
    [Serializable]
    public class EcrCashier : IEcrCashier
    {
        private int _cashier;
        private string _pin;
        /// <summary>
        /// Գանձապահի (օպերատորի) համարը
        /// </summary>
        public int Cashier { get { return _cashier; } set { _cashier = value; } }
        /// <summary>
        /// Գանձապահի PIN կոդը
        /// </summary>
        public string Pin { get { return _pin; } set { _pin = value; } }
        /// <summary>
        /// Դատարկ գանձապահ (սերիալիզացիայի համար)
        /// </summary>
        public EcrCashier()
        {

        }
        /// <summary>
        /// Ստեղծում է գանձապահը
        /// </summary>
        /// <param name="cashier">Գանձապահի համարը</param>
        /// <param name="pin">Գանձապահի PIN կոդը</param>
        public EcrCashier(short cashier, string pin)
            : this()
        {
            _cashier = cashier;
            _pin = pin;
        }
    }

    /// <summary>
    /// Գործող օպերատոր
    /// </summary>
    [Serializable]
    public class Client
    {
        /// <summary>
        /// Օպերատորի ունիկալ համարը, որը նաև մուտքանունն է
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Օպերատորի անունը
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Օպերատորին վերագրած բաժինների ունիկալ համարները
        /// </summary>
        public int[] Deps { get; set; }
    }

    /// <summary>
    /// ՀԴՄ օպերատորների և բաժիններ
    /// </summary>
    [Serializable]
    public class UsersAndDepartments
    {
        /// <summary>
        /// Գործող օպերատորների ցանկը
        /// </summary>
        public List<Client> c;

        /// <summary>
        /// Բաժինների ցանկը:
        /// </summary>
        public List<Department> d;
    }

    /// <summary>
    /// Վճարային համակարգեր
    /// </summary>
    [Serializable]
    public class PaymentSystemsModel
    {
        /// <summary>
        /// ՀԴՄ սարքում առկա վճարային համակարգերը
        /// </summary>
        public List<PaymentSystem> PaymentSystems;
    }

    /// <summary>
    /// Վճարային համակարգ
    /// </summary>
    [Serializable]
    public class PaymentSystem
    {
        /// <summary>
        /// Կոդ։ Առկա կոդերը ներկայացված են ստորև բերված աղյուսակում։
        /// </summary>
        public int code { get; set; }

        /// <summary>
        /// Անվանում
        /// </summary>
        public string name { get; set; }
    }

    /// <summary>
    /// Բաժին
    /// </summary>
    [Serializable]
    public class Department : IEcrDepartment
    {
        /// <summary>
        /// Բաժնի ունիկալ համարը
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Բաժնի անվանումը
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Բաժնի հարկման տեսակ
        /// </summary>
        public int Type { get; set; }

        /// <summary>
        /// Բաժնի հարկման անվանումը
        /// </summary>
        [XmlIgnore]
        public string Description { get { return string.Format("{0} ({1})", Name, EnumHelper.GetEnumDescription((TypeOfTaxes)Type)); } }
    }


    /// <summary>
    /// 4.6.3 Կտրոնի էջագլխի (headers) կամ էջատակի (footers) մեկ տող։
    /// Դաշտերի անունները համընկնում են ՀԴՄ-ին ուղարկվող JSON-ի դաշտերի հետ։
    /// </summary>
    public class ReceiptHeader
    {
        /// <summary>
        /// Տառաչափի նվազագույն արժեքը
        /// </summary>
        public const int MinFontSize = 1;

        /// <summary>
        /// Տառաչափի առավելագույն արժեքը
        /// </summary>
        public const int MaxFontSize = 5;

        /// <summary>
        /// Հավասարեցում՝ 1-ձախ, 2-կենտրոն, 3-աջ (տես <see cref="ReceiptLineAlign"/>)։ Լռելյայն՝ 1։
        /// </summary>
        public int align = (int)ReceiptLineAlign.Left;

        /// <summary>
        /// Թավ տառատեսակ։ Լռելյայն՝ false։
        /// </summary>
        public bool bold = false;

        /// <summary>
        /// Տառաչափ (Font size)՝ <see cref="MinFontSize"/>-ից <see cref="MaxFontSize"/> (1-5)։ Լռելյայն՝ 2։
        /// </summary>
        public int fsize = 2;

        /// <summary>
        /// Տողի տեքստը։ Պարտադիր է, դատարկ տեքստով տողը չի ուղարկվում ՀԴՄ։
        /// </summary>
        public string text = string.Empty;
    }

    /// <summary>
    /// Կտրոնի ապրանք (4.5.4-ի items տարր)։ Արժեքները կլորացվում և կրճատվում են ՀԴՄ-ի սահմանափակումներով
    /// </summary>
    [Serializable]
    public class EcrProduct : IEcrProduct
    {
        #region Internal property
        private decimal _qty;
        private decimal _price;
        private decimal? _discount;
        private decimal? _additionalDiscount;
        private string _productName;
        private string _unit;
        private string _productCode;

        #endregion

        #region Extrnal properties
        /// <summary>
        /// ՀԴՄ-ի բաժնի համարը
        /// </summary>
        public int dep { get; set; }
        /// <summary>
        /// Քանակ (կլորացվում է մինչև 3 նիշ)
        /// </summary>
        public decimal qty { get { return _qty; } set { _qty = Math.Round(value, 3); } }
        /// <summary>
        /// Միավորի գին (կլորացվում է մինչև 2 նիշ)
        /// </summary>
        public decimal price { get { return _price; } set { _price = Math.Round(value, 2); } }

        /// <summary>
        /// Զեղչ (կլորացվում է մինչև 2 նիշ) կամ null
        /// </summary>
        public decimal? discount
        {
            get { return _discount; }
            set { _discount = value!=null? Math.Round(value.Value, 2):(decimal?) null; }
        }

        /// <summary>
        /// Զեղչի տեսակը (DiscountType) կամ null
        /// </summary>
        public int? discountType { get; set; }

        /// <summary>
        /// Լրացուցիչ զեղչ (կլորացվում է մինչև 2 նիշ) կամ null
        /// </summary>
        public decimal? additionalDiscount
        {
            get { return _additionalDiscount; }
            set { _additionalDiscount = value != null ? Math.Round(value.Value, 2) : (decimal?)null; }
        }

        /// <summary>
        /// Լրացուցիչ զեղչի տեսակը (DiscountType) կամ null
        /// </summary>
        public int? additionalDiscountType { get; set; }

        /// <summary>
        /// Ապրանքի կոդ (կրճատվում է մինչև 50 նիշ)
        /// </summary>
        public string productCode
        {
            get { return !string.IsNullOrEmpty(_productCode) && _productCode.Length > 50 ? _productCode.Substring(0, 50) : _productCode; }
            set { _productCode = value; }
        }

        /// <summary>
        /// Ապրանքի անվանում (կրճատվում է մինչև 25 նիշ)
        /// </summary>
        public string productName
        {
            get { return !string.IsNullOrEmpty(_productName) && _productName.Length > 25 ? _productName.Substring(0, 25) : _productName; }
            set { _productName = value; }
        }
        /// <summary>
        /// ԱԴԳՏ կոդ կամ null
        /// </summary>
        public string adgCode { get; set; }
        /// <summary>
        /// Չափման միավոր (կրճատվում է մինչև 50 նիշ)
        /// </summary>
        public string unit
        {
            get { return !string.IsNullOrEmpty(_unit) && _unit.Length > 50 ? _unit.Substring(0, 50) : _unit; }
            set { _unit = value; }
        }

        #endregion

        #region Constructors
        /// <summary>
        /// Ստեղծում է ապրանքը (ԱԴԳՏ կոդը՝ null)
        /// </summary>
        /// <param name="code">Ապրանքի կոդ</param>
        /// <param name="product">Ապրանքի անվանում</param>
        /// <param name="mu">Չափման միավոր</param>
        public EcrProduct(string code, string product, string mu)
        {
            adgCode = null;
            productCode = code;
            productName = product;
            unit = mu;
        }
        #endregion
    }

    /// <summary>
    /// Վճարման գումարները և վճարային համակարգը (կտրոնի տպման և վերադարձի համար)։
    /// Գումարները կլորացվում են մինչև 2 նիշ
    /// </summary>
    [Serializable]
    public class EcrPaid : IEcrPaid
    {
        #region Internal properties

        private double? _paidAmount;
        private double? _paidAmountCard;
        private double? _partialAmount = 0;
        private double? _prePaymentAmount = 0;
        #endregion

        #region External properties
        /// <summary>
        /// Կանխիկ (առձեռն) գումար կամ null
        /// </summary>
        public double? PaidAmount
        {
            get { return _paidAmount; }
            set { _paidAmount = value.HasValue ? Math.Round(value.Value, 2) : (double?)null; }
        }
        /// <summary>
        /// Անկանխիկ գումար կամ null
        /// </summary>
        public double? PaidAmountCard
        {
            get { return _paidAmountCard; }
            set { _paidAmountCard = value.HasValue? Math.Round(value.Value, 2): (double?)null;}
        }
        /// <summary>
        /// Մասնակի վճարման գումար (լռելյայն՝ 0)
        /// </summary>
        public double? PartialAmount
        {
            get { return _partialAmount; }
            set { _partialAmount = value.HasValue? Math.Round(value.Value, 2): (double?)null; }
        }
        /// <summary>
        /// Կանխավճարի օգտագործման գումար (լռելյայն՝ 0)
        /// </summary>
        public double? PrePaymentAmount
        {
            get { return _prePaymentAmount; }
            set { _prePaymentAmount = value.HasValue? Math.Round(value.Value, 2): (double?)null; ; }
        }
        /// <summary>
        /// Անկանխիկ վճարման համար օգտագործվում է արտաքին POS տերմինալ
        /// </summary>
        public bool UseExtPos { get; set; }
        /// <summary>
        /// Վճարային համակարգի կոդը (UseExtPos-ը false-ի դեպքում) կամ null
        /// </summary>
        public int? PaymentSystem { get; set; }
        #endregion
    }

    /// <summary>
    /// Կտրոնի լրացուցիչ տվյալներ (գնորդի ՀՎՀՀ, emark կոդեր)
    /// </summary>
    [Serializable]
    public class EcrTickedAdditionalData : IEcrTickedAdditonalData
    {
        /// <summary>
        /// Գնորդի ՀՎՀՀ 8 նիշանոց թիվ կամ null
        /// </summary>
        public string PartnerTin { get; set; }

        /// <summary>
        /// Կտրոնում առկա ապրանքների emark կոդերը string-երի զանգվածի տեսքով
        /// </summary>
        public string[] EMarks { get; set; }
    }
    #endregion
}
