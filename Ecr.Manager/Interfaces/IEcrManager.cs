using System;
using System.Collections.Generic;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Models;

namespace Ecr.Manager.Interfaces
{
    public delegate void OnMessageDelegate(string message);
    public delegate void OnErrorDelegate(Exception ex);
    /// <summary>
    /// 
    /// </summary>
    //[ComVisible(true)]
    public interface IEcrManager
    {
        #region Evens
        /// <summary>
        /// On Error event
        /// </summary>
        event OnMessageDelegate OnMessageEvent;
        event OnErrorDelegate OnErrorEvent;
        #endregion Events

        EcrResponse Result { get; }

        #region Log
        /// <summary>
        /// Միացնում է լոգը նշված ֆայլում (լռելյայն անջատված է)։
        /// Ազդում է ամբողջ պրոցեսի վրա։
        /// </summary>
        /// <param name="logFilePath">Լոգ ֆայլի հասցե</param>
        void EnableLog(string logFilePath);

        /// <summary>
        /// Անջատում է լոգը
        /// </summary>
        void DisableLog();

        /// <summary>
        /// true, եթե լոգը միացված է
        /// </summary>
        bool IsLogEnabled { get; }
        #endregion Log
        #region Connections

        /// <summary>
        /// Կապի ստուգում
        /// </summary>
        /// <returns></returns>
        //[ComVisible(true)]
        bool TryConnection();

        /// <summary>
        /// ECR ծառայության (սերվերի) և դրա միջոցով ՀԴՄ-ի կապի ստուգում՝ կարգավորումների Ip:Port-ով
        /// </summary>
        /// <returns>true, եթե ծառայությունը հասանելի է, և ՀԴՄ-ն կապի մեջ է</returns>
        bool TryEcrConnection();

        /// <summary>
        /// ՀԴՄ օպերատորորի մուտք
        /// </summary>
        /// <returns></returns>
        bool TryOperatorLogin();

        #endregion

        #region Print
        /// <summary>
        /// ՀԴՄ կտրոնի տպում
        /// </summary>
        /// <param name="productItems"></param>
        /// <param name="paid"></param>
        /// <returns></returns>
        ResponseReceiptModel PrintReceiptTicket(List<IEcrProduct> productItems, IEcrPaid paid, IEcrTickedAdditonalData tickedAdditonalData);
        /// <summary>
        /// ՀԴՄ կանխավճարի կտրոնի տպում (mode = 3)։
        /// Եթե գումար փոխանցված չէ (paid-ը null է կամ կանխիկ և անկանխիկ գումարները 0 են),
        /// բացվում է կանխավճարի պատուհանը, որտեղ օգտվողը լրացնում է տվյալները։
        /// </summary>
        /// <param name="paid">Կանխավճարի գումարները (կանխիկ, անկանխիկ) և վճարային համակարգը կամ null</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի, դադարեցման կամ չեղարկման դեպքում</returns>
        ResponseReceiptModel PrintPrepaymentTicket(IEcrPaid paid, string partnerTin);
        /// <summary>
        /// ՀԴՄ պարզ կտրոնի տպում (mode = 1)՝ բաժնով, առանց ապրանքների։
        /// </summary>
        /// <param name="dep">ՀԴՄ-ի բաժնի համարը, null՝ վերցվում է կարգավորումների գանձապահի բաժինը</param>
        /// <param name="paid">Վճարված գումարները և վճարային համակարգը</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ կամ null</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի կամ դադարեցման դեպքում</returns>
        ResponseReceiptModel PrintSimpleTicket(int? dep, IEcrPaid paid, string partnerTin);
        /// <summary>
        /// ՀԴՄ վերջին կտրոնի կրկնօրինակի տպում
        /// </summary>
        /// <param name="getResponse">Չի օգտագործվում, պահված է համատեղելիության համար (4.5.5-ը պատասխանի մարմին չունի)</param>
        /// <returns></returns>
        bool PrintReceiptLatestCopy(bool getResponse = true);
        #endregion

        #region Return recipt ticket

        /// <summary>
        /// ՀԴՄ վերադարձվող կտրոնի ստացում
        /// </summary>
        /// <param name="returnTicketValue"></param>
        /// <returns></returns>
        ReturnReceiptResponseModel GetReceiptReturnTicket(string returnTicketValue, string crn = null);

        /// <summary>
        /// ՀԴՄ վերադարձի կտրոնի ստացում, տպում
        /// </summary>
        /// <param name="returnAll"></param>
        /// <returns></returns>
        void PrintReceiptReturnTicket(Action<string> callback = null);

        /// <summary>
        /// 4.5.4 ՀԴՄ վերադարձի կտրոնի տպում
        /// </summary>
        /// <param name="returnTicketValue"></param>
        /// <param name="returnItemsList"></param>
        /// <param name="paid"></param>
        /// <returns></returns>
        ResponseReceiptModel PrintReceiptReturnTicket(int returnTicketValue, IEcrReturnItem[] returnItemsList, EcrPaid paid);

        /// <summary>
        /// 4.5.7 ՀԴՄ վերադարձի կտրոնի տպում արդեն ստացված կտրոնով (GetReceiptReturnTicket)՝
        /// առանց 4.5.6-ը կրկին ուղարկելու։ Վերադարձվող կտրոնի համարը վերցվում է ticket.rseq-ից։
        /// </summary>
        /// <param name="returnTicketValue">Վերադարձվող կտրոնի համար (օգտագործվում է, եթե ticket-ը null է)</param>
        /// <param name="returnItemsList">Վերադարձվող ապրանքներ, null՝ ամբողջական վերադարձ</param>
        /// <param name="paid">Մասնակի վերադարձի գումարներ</param>
        /// <param name="ticket">Արդեն ստացված կտրոնը, null՝ կտրոնը կստացվի ՀԴՄ-ից</param>
        /// <returns></returns>
        ResponseReceiptModel PrintReceiptReturnTicket(int returnTicketValue, IEcrReturnItem[] returnItemsList, EcrPaid paid, IReturnReceiptResponseModel ticket);

        /// <summary>
        /// 4.5.7 Կանխավճարի կտրոնի վերադարձ՝ paid-ի կանխիկ և անկանխիկ գումարներով։
        /// Կտրոնը ստուգվում է (կանխավճարի կտրոն է, գումարները չեն գերազանցում կտրոնի մասերը)։
        /// Եթե գումար փոխանցված չէ (paid-ը null է կամ գումարները 0 են), բացվում է կանխավճարի վերադարձի պատուհանը,
        /// որտեղ կտրոնը բեռնվում է, ցուցադրվում է նրա գումարը, և օգտվողը նշում է վերադարձվող գումարը։
        /// </summary>
        /// <param name="ticketNumber">Վերադարձվող կանխավճարի կտրոնի համար</param>
        /// <param name="paid">Վերադարձվող գումարները (կանխիկ, անկանխիկ) կամ null</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null՝ կարգավորումների Crn</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի, դադարեցման կամ չեղարկման դեպքում</returns>
        ResponseReceiptModel PrintPrepaymentReturnTicket(int ticketNumber, IEcrPaid paid, string crn = null);

        /// <summary>
        /// ՀԴՄ կտրոնի տպում Excel ֆայլից
        /// </summary>
        /// <param name="filePath"></param>
        /// <param name="addVat"></param>
        /// <returns></returns>
        bool PrintReceiptFromExcelFile(string filePath = null, bool addVat = true, IEcrTickedAdditonalData tickedAdditonalData = null);
        #endregion Return receipt ticket

        #region Report
        /// <summary>
        /// ՀԴՄ հաշվետվության տպում
        /// </summary>
        /// <param name="report"></param>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <returns></returns>
        bool GetReport(ReportType report, long startDate, long endDate);
        /// <summary>
        /// ՀԴՄ հաշվետվության տպում
        /// </summary>
        /// <param name="report"></param>
        /// <returns></returns>
        bool GetReport(ReportType report);

        /// <summary>
        /// ՀԴՄ X հաշվետվության տպում
        /// </summary>
        /// <returns></returns>
        bool GetReportX();

        /// <summary>
        /// ՀԴՄ X հաշվետվության տպում
        /// </summary>
        /// <param name="startDate">Սկիզբը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <param name="endDate">Ավարտը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <returns></returns>
        bool GetReportX(long startDate, long endDate);

        /// <summary>
        /// ՀԴՄ Z հաշվետվության տպում
        /// </summary>
        /// <returns></returns>
        bool GetReportZ();

        /// <summary>
        /// ՀԴՄ Z հաշվետվության տպում
        /// </summary>
        /// <param name="startDate">Սկիզբը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <param name="endDate">Ավարտը՝ Unix timestamp միլիվայրկյաններով (EcrConvert.ConvertDatetimeToUnixTimestamp)</param>
        /// <returns></returns>
        bool GetReportZ(long startDate, long endDate);
        #endregion

        #region Cash receipts or withdrawal
        /// <summary>
        /// Կանխիկի մուտք
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="description"></param>
        /// <returns></returns>
        bool SetCashReceipt(double amount, string description);
        /// <summary>
        /// Կանխիկի ելք
        /// </summary>
        /// <param name="amount"></param>
        /// <param name="description"></param>
        /// <returns></returns>
        bool SetCashWithdrawal(double amount, string description);
        #endregion

        #region Ecr data

        /// <summary>
        /// ՀԴՄ օպերատորների և բաժինների ստացում
        /// </summary>
        /// <returns></returns>
        UsersAndDepartments GetUsersDepsList();

        /// <summary>
        /// 4.6 Սարքի ամսաթվի և ժամի ստացում
        /// </summary>
        /// <returns></returns>
        string GetEcrDateTime();

        /// <summary>
        /// 4.6.1 Կտրոնի ձևանմուշի տպում
        /// </summary>
        void PrintBlankTicket();

        /// <summary>
        /// 4.7 ՀԴՄ համաժամանակեցում
        /// </summary>
        bool EcrSyncronization();

        /// <summary>
        /// 4.8 ՀԴՄ սարքում առկա վճարային համակարգերի ցանկի ստացում
        /// (պահանջվում է ընթացիկ սեսիա)։
        /// </summary>
        /// <returns></returns>
        List<PaymentSystem> GetPaymentSystems();

        /// <summary>
        /// 4.6.3 ՀԴՄ էջագլխի և էջատակի կարգավորում
        /// align: 1-ձախ, 2-կենտրոն, 3-աջ; fsize: 1-5
        /// </summary>
        /// <param name="headers">Էջագլխի տողեր</param>
        /// <param name="footers">Էջատակի տողեր</param>
        /// <returns></returns>
        bool ConfigureReceiptHeaderFooter(List<ReceiptHeader> headers, List<ReceiptHeader> footers);

        /// <summary>
        /// 4.6.4 ՀԴՄ էջագլխի կարգավորում (Լոգո)
        /// Նկարը պետք է լինի BMP ձևաչափի և չպարունակի 4 բիտից ավել գույներ
        /// </summary>
        /// <param name="bmpBytes">BMP ֆայլի բայթերը</param>
        /// <returns></returns>
        bool ConfigureReceiptLogo(byte[] bmpBytes);

        /// <summary>
        /// 4.9 Մեկ eMark կոդի ստուգում
        /// </summary>
        /// <param name="emark">eMark կոդ (29-110 նիշ)</param>
        /// <returns></returns>
        bool CheckEmark(string emark);

        #endregion Ecr data
    }
}