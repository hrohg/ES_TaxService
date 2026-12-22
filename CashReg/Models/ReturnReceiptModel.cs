using System.Globalization;
using CashReg.Interfaces;
using Newtonsoft.Json;

namespace CashReg.Models
{
    /// <summary>
    /// ՀԴՄ վերադարձվող կտրոնի ստացում
    /// Հարցում
    /// </summary>
    public class ReturnReceiptRequestModel
    {
        #region External properties
        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get; private set; }
        /// <summary>
        /// Վերադարձվող կտրոնի համար
        /// </summary>
        public string receiptID { get; private set; }
        /// <summary>
        /// Վերադարձվող կտրոնը տպած սարքի գրանցման համար
        /// </summary>
        public string crn { get; private set; }
        #endregion
        /// <summary>
        /// Ստեղծում է 4.5.6 կտրոնի ստացման հարցումը
        /// </summary>
        /// <param name="seqValue">Հարցման հերթական համարը</param>
        /// <param name="receiptIdValue">Վերադարձվող կտրոնի համար</param>
        /// <param name="crnValue">Վերադարձվող կտրոնը տպած սարքի գրանցման համար</param>
        public ReturnReceiptRequestModel(int seqValue, string receiptIdValue, string crnValue)
        {
            seq = seqValue;
            receiptID = receiptIdValue;
            crn = crnValue;
        }
    }

    /// <summary>
    /// ՀԴՄ վերադարձվող կտրոնի ստացում
    /// Պատասխան
    /// </summary>
    public class ReturnReceiptResponseModel : IReturnReceiptResponseModel
    {
        #region External properties
        /// <summary>
        /// Կտրոնի հերթական համարը (4.5.7-ին ուղարկվում է որպես returnTicketId)
        /// </summary>
        public long rseq { get; set; }
        /// <summary>
        /// Գանձապահի ID
        /// </summary>
        public string cid { get; set; }
        /// <summary>
        /// Կտրոնի գրանցման / տպման ամսաթիվ ու ժամ Գրինվիչի ժամանակով
        /// </summary>
        public string time { get; set; }
        /// <summary>
        /// Ընդամենը գումար
        /// </summary>
        public string ta { get; set; }
        /// <summary>
        /// Առձեռն (կանխիկ) վճարված գումար
        /// </summary>
        public string cash { get; set; }
        /// <summary>
        /// Անկանխիկ վճարված գումար
        /// </summary>
        public string card { get; set; }
        /// <summary>
        /// Մասնակի վճարված գումար
        /// </summary>
        public string ppa { get; set; }
        /// <summary>
        /// Օգտագործված կանխավճարի գումար
        /// </summary>
        public string ppu { get; set; }
        
        /// <summary>
        /// Գործարքի տիպ
        /// 0 – Վաճառք
        /// 2 – Վերադարձ
        /// 3 – Կանխավճար
        /// </summary>
        public string saleType { get; set; }

        /// <summary>
        /// Վաճառքի կտրոնի տիպը՝ 
        /// 1 – Պարզ 
        /// 2 - Ապրանքներով
        /// </summary>
        public int subType { get; set; }

        /// <summary>
        /// Պարզ կտրոնի բաժնի համար
        /// </summary>
        public int did { get; set; }

        /// <summary>
        /// Գնորդի ՀՎՀՀ 8 նիշանոց թիվ կամ null
        /// </summary>
        public string pTin { get; set; }

        /// <summary>
        /// Վերադարձի կտրոնի դեպքում՝ վերադարձված կտրոնի համարը
        /// </summary>
        public string Ref { get; set; }

        /// <summary>
        /// Վերադարձի կտրոնի դեպքում՝ վերադարձված կտրոնը տպած ՀԴՄ-ի գրանցման համարը
        /// </summary>
        public string refcrn { get; set; }

        /// <summary>
        /// Կտրոնում առկա ապրանքների emark կոդերը string-երի զանգվածի տեսքով
        /// </summary>
        public string[] eMarks { get; set; }

        /// <summary>
        /// Կտրոնի պարունակությունը (ապրանքների տողեր)
        /// </summary>
        public TotalModel[] totals { get; set; }
        #endregion
    }

    /// <summary>
    /// Կտրոնի պարունակությունը (ապրանքներ):
    /// </summary>
    public class TotalModel : ITotalModel
    {
        #region External properties
        /// <summary>
        /// Բաժնի համար
        /// </summary>
        public string did { get; set; }
        /// <summary>
        /// Բաժնի ԱԱՀ
        /// </summary>
        public string dt { get; set; }
        /// <summary>
        /// Բաժնի հարկման ռեժիմ
        /// </summary>
        public string Dtm { get; set; }
        /// <summary>
        /// Ընդամենը գումար առանց ԱԱՀ
        /// </summary>
        public string t { get; set; }
        /// <summary>
        /// Ընդամենը գումար ԱԱՀ-ով (ներառում է զեղչը)
        /// </summary>
        public string tt { get; set; }
        /// <summary>
        /// Ապրանքի կոդ
        /// </summary>
        public string gc { get; set; }
        /// <summary>
        /// Ապրանքի անուն
        /// </summary>
        public string gn { get; set; }
        /// <summary>
        /// Ապրանքի քանակ (տեքստ, ինչպես ստացվել է ՀԴՄ-ից)
        /// </summary>
        public string qty { get; set; }
        /// <summary>
        /// Ապրանքի գին
        /// </summary>
        public string p { get; set; }
        /// <summary>
        /// ԱԴԳՏ կոդ
        /// </summary>
        public string adg { get; set; }
        /// <summary>
        /// Ապրանքի չափման միավոր
        /// </summary>
        public string mu { get; set; }
        /// <summary>
        /// Զեղչ
        /// </summary>
        public string dsc { get; set; }
        /// <summary>
        /// Համամասնորեն բաշխված լրացուցիչ զեղչ
        /// </summary>
        public string adsc { get; set; }
        /// <summary>
        /// Զեղչի տեսակ
        /// </summary>
        public string dsct { get; set; }
        /// <summary>
        /// Ապրանքի տողի հերթական համարը կտրոնում (մասնակի վերադարձում՝ ReturnItem.RpId)
        /// </summary>
        public string rpid { get; set; }

        /// <summary>
        /// Ապրանքի քանակը թվով (qty-ն կարդացված InvariantCulture-ով, "," կամ "." բաժանիչով), դատարկի դեպքում՝ 0
        /// </summary>
        public double Quantity { get => string.IsNullOrEmpty(qty) ? 0 : double.Parse(qty.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture); }
        #endregion
    }

    /// <summary>
    /// ՀԴՄ վերադարձի կտրոնի տպում
    /// Կոդավորումը՝ սեսիայի բանալիով
    /// Հարցում՝
    /// </summary>
    public class PrintReturnReceiptRequestModel
    {
        #region External properties
        /// <summary>
        /// Հարցման հերթական համարը
        /// </summary>
        public int seq { get; private set; }

        /// <summary>
        /// Վերադարձվող կտրոնը տպած սարքի գրանցման համար
        /// </summary>
        public string crn { get; private set; }
        /// <summary>
        /// Վերադարձվող կտրոնի համար
        /// </summary>
        public int returnTicketId { get; private set; }

        /// <summary>
        /// Առձեռն (կանխիկ) վերադարձվող գումար
        /// Տվյալն ուղարկվում է եթե կատարվել է մասնակի վերադարձ
        /// </summary>
        public double? cashAmountForReturn { get; private set; }
        /// <summary>
        /// Անկանխիկ վերադարձվող գումար
        /// Տվյալն ուղարկվում է եթե կատարվել է մասնակի վերադարձ
        /// </summary>
        public double? cardAmountForReturn { get; private set; }

        /// <summary>
        /// Օգտագործված կանխավճարի վերադարձվող գումար:
        /// Տվյալն ուղարկվում է եթե կատարվել է մասնակի վերադարձ
        /// </summary>
        public decimal? prePaymentAmountForReturn { get; private set; }

        /// <summary>
        /// Գործարքի նույնականացուցիչ:
        /// 12 նիշ
        /// null-ի դեպքում դաշտը չի ուղարկվում (ինչպես մինչև 2026 թ.)
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string rrn { get; set; }

        /// <summary>
        /// Վճարային տերմինալի նույնականացման համար
        /// 8 նիշ
        /// null-ի դեպքում դաշտը չի ուղարկվում (ինչպես մինչև 2026 թ.)
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string terminalId { get; set; }
        
        /// <summary>
        /// Կտրոնում առկա ապրանքների emark կոդերը string-երի զանգվածի տեսքով
        /// </summary>
        public string[] eMarks { get; set; }

        /// <summary>
        /// Վերադարձվող ապրանքների տվյալներ: Տվյալը ուղարկվում է միայն եթե տեղի է ունեցել ապրանքներով կտրոնի մասնակի վերադարձ:        
        /// </summary>
        public IEcrReturnItem[] returnItemList { get; private set; }
        #endregion
        /// <summary>
        /// Ամբողջական վերադարձի հարցում (առանց ապրանքների և գումարների)
        /// </summary>
        /// <param name="seqValue">Հարցման հերթական համարը</param>
        /// <param name="crnValue">Վերադարձվող կտրոնը տպած սարքի գրանցման համար</param>
        /// <param name="ticketId">Վերադարձվող կտրոնի համար</param>
        public PrintReturnReceiptRequestModel(int seqValue, string crnValue, int ticketId)
        {
            seq = seqValue;
            crn = crnValue;
            returnTicketId = ticketId;
        }
        /// <summary>
        /// Վերադարձի հարցում ապրանքներով և կանխիկ/անկանխիկ գումարներով
        /// </summary>
        /// <param name="seq">Հարցման հերթական համարը</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած սարքի գրանցման համար</param>
        /// <param name="returnTicketId">Վերադարձվող կտրոնի համար</param>
        /// <param name="returnItemList">Վերադարձվող ապրանքներ, null՝ առանց ապրանքների</param>
        /// <param name="cashAmountForReturn">Կանխիկ վերադարձվող գումար կամ null</param>
        /// <param name="cardAmountForReturn">Անկանխիկ վերադարձվող գումար կամ null</param>
        public PrintReturnReceiptRequestModel(int seq, string crn, int returnTicketId, IEcrReturnItem[] returnItemList, double? cashAmountForReturn, double? cardAmountForReturn)
            : this(seq, crn, returnTicketId)
        {
            SetReturnItems(returnItemList, cashAmountForReturn, cardAmountForReturn);
        }
        /// <summary>
        /// Վերադարձի հարցում ապրանքներով, կանխիկ/անկանխիկ և կանխավճարի գումարներով
        /// </summary>
        /// <param name="seq">Հարցման հերթական համարը</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած սարքի գրանցման համար</param>
        /// <param name="returnTicketId">Վերադարձվող կտրոնի համար</param>
        /// <param name="returnItemList">Վերադարձվող ապրանքներ, null՝ առանց ապրանքների</param>
        /// <param name="cashAmountForReturn">Կանխիկ վերադարձվող գումար կամ null</param>
        /// <param name="cardAmountForReturn">Անկանխիկ վերադարձվող գումար կամ null</param>
        /// <param name="prePaymentAmountForReturn">Օգտագործված կանխավճարի վերադարձվող գումար կամ null</param>
        public PrintReturnReceiptRequestModel(int seq, string crn, int returnTicketId, IEcrReturnItem[] returnItemList, double? cashAmountForReturn, double? cardAmountForReturn, decimal? prePaymentAmountForReturn)
            : this(seq, crn, returnTicketId)
        {
            SetReturnItems(returnItemList, cashAmountForReturn, cardAmountForReturn, prePaymentAmountForReturn);
        }
        #region External methods
        /// <summary>
        /// Լրացնում է վերադարձվող ապրանքները և կանխիկ/անկանխիկ գումարները
        /// </summary>
        /// <param name="itemList">Վերադարձվող ապրանքներ կամ null</param>
        /// <param name="cashAmount">Կանխիկ վերադարձվող գումար կամ null</param>
        /// <param name="cardAmount">Անկանխիկ վերադարձվող գումար կամ null</param>
        public void SetReturnItems(IEcrReturnItem[] itemList, double? cashAmount, double? cardAmount)
        {
            returnItemList = itemList;
            cashAmountForReturn = cashAmount;
            cardAmountForReturn = cardAmount;
        }
        /// <summary>
        /// Լրացնում է վերադարձվող ապրանքները, կանխիկ/անկանխիկ և կանխավճարի գումարները
        /// </summary>
        /// <param name="itemList">Վերադարձվող ապրանքներ կամ null</param>
        /// <param name="cashAmount">Կանխիկ վերադարձվող գումար կամ null</param>
        /// <param name="cardAmount">Անկանխիկ վերադարձվող գումար կամ null</param>
        /// <param name="prePaymentAmount">Օգտագործված կանխավճարի վերադարձվող գումար կամ null</param>
        public void SetReturnItems(IEcrReturnItem[] itemList, double? cashAmount, double? cardAmount, decimal? prePaymentAmount)
        {
            SetReturnItems(itemList, cashAmount, cardAmount);
            prePaymentAmountForReturn = prePaymentAmount;
        }
        #endregion
    }

    /// <summary>
    /// Վերադարձվող ապրանքների տվյալներ: Տվյալը
    /// ուղարկվում է միայն եթե տեղի է ունեցել
    /// ապրանքներով կտրոնի մասնակի վերադարձ:
    /// </summary>
    public class ReturnItem : IEcrReturnItem
    {
        #region External properties
        /// <summary>
        /// Ապրանքի տողի հերթական համարը կտրոնում (4.5.6-ի rpid)
        /// </summary>
        [JsonProperty("rpid")]
        public long RpId { get; private set; }
        /// <summary>
        /// Տվյալ տողի վերադարձվող ապրանքի քանակը
        /// </summary>
        [JsonProperty("quantity")]
        public double Quantity { get; private set; }
        #endregion
        /// <summary>
        /// Ստեղծում է վերադարձվող ապրանքի տողը
        /// </summary>
        /// <param name="rpId">Ապրանքի տողի հերթական համարը կտրոնում</param>
        /// <param name="qty">Վերադարձվող քանակը</param>
        public ReturnItem(int rpId, double qty)
        {
            RpId = rpId;
            Quantity = qty;
        }

        /// <summary>
        /// Ապրանքի emark կոդերը (ՀԴՄ-ին այս դաշտով չեն ուղարկվում)
        /// </summary>
        [JsonIgnore]
        public string[] Emarks { get; set; }
    }
}
