using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;
using CashReg.Enums;
using CashReg.Interfaces;

namespace CashReg.Helper
{
    /// <summary>
    /// Թվարկումների օգնական մեթոդներ (ՀԴՄ բաժիններ ըստ հարկման տեսակի)
    /// </summary>
    public static class Enumerations
    {        

        /// <summary>
        /// Վերադարձնում է բաժինների ցանկը՝ մեկ բաժին TypeOfTaxes-ի յուրաքանչյուր արժեքի համար
        /// (Id-ն և Type-ը հավասար են հարկման տեսակի կոդին)
        /// </summary>
        /// <returns>Բաժինների ցանկը</returns>
        public static List<IEcrDepartment> GetEcrDepartments()
        {
            return new List<IEcrDepartment>((((TypeOfTaxes[])Enum.GetValues(typeof(TypeOfTaxes))).Select(s => new Department { Type = (int)s, Id = (int)s, Name = GetEcrDepartmentDescription(s) }).ToList()));
        }

        /// <summary>
        /// Հարկման տեսակի նկարագրությունը՝ կոդով սկսվող («1 ԱԱՀ ով հարկվող» և այլն)
        /// </summary>
        /// <param name="typeOfTaxes">Հարկման տեսակը</param>
        /// <returns>Նկարագրությունը</returns>
        /// <exception cref="ArgumentOutOfRangeException">Անհայտ հարկման տեսակի դեպքում</exception>
        public static string GetEcrDepartmentDescription(TypeOfTaxes typeOfTaxes)
        {
            string description;
            switch (typeOfTaxes)
            {
                case TypeOfTaxes.None:
                    description = "0 Անհայտ հարկման տեսակ";
                    break;
                case TypeOfTaxes.WithVat:
                    description = "1 ԱԱՀ ով հարկվող";
                    break;
                case TypeOfTaxes.WithoutVat:
                    description = "2 ԱԱՀ ով չհարկվող";
                    break;
                case TypeOfTaxes.TurnoverTax:
                    description = "3 Շրջանառության հարկ";
                    break;
                case TypeOfTaxes.PatentFee:
                    description = "4 Արտոնագրային վճար";
                    break;
                case TypeOfTaxes.FixedFee:
                    description = "5 Հաստատագրված վճար";
                    break;
                case TypeOfTaxes.FamilyBusiness:
                    description = "6 Ընտանեկան ձեռնարկատիրություն";
                    break;
                case TypeOfTaxes.MicroBusiness:
                    description = "7 Միկրո ձեռնարկատիրություն";
                    break;
                default:
                    throw new ArgumentOutOfRangeException("typeOfTaxes", typeOfTaxes, null);
            }
            return description;
        }        
    }

    #region Enums

    /// <summary>
    /// Գործարքի տիպ (արձանագրության կոդը Description-ում է, ոչ թե enum-ի թվային արժեքում)
    /// </summary>
    public enum ActionType
    {
        /// <summary>
        /// Վաճառք (կոդ 0)
        /// </summary>
        [Description("0")]
        Sale,
        /// <summary>
        /// Վերադարձ (կոդ 2)
        /// </summary>
        [Description("2")]
        Return,
        /// <summary>
        /// Կանխավճար (կոդ 3)
        /// </summary>
        [Description("3")]
        Deposit
    }

    /// <summary>
    /// Շահում
    /// </summary>
    public enum Prize
    {
        /// <summary>
        /// Կտրոնը շահել է
        /// </summary>
        [Description("Դուք շահել եք")]
        Prize = 1,
        /// <summary>
        /// Կտրոնը չի շահել
        /// </summary>
        [Description("Կտրոնը չի շահել")]
        NoPrize = 0
    }

    /// <summary>
    /// ՀԴՄ հաշվետվության տեսակը
    /// </summary>
    public enum ReportType
    {
        /// <summary>
        /// X հաշվետվություն (ընթացիկ, առանց հերթափոխի փակման)
        /// </summary>
        X = 1,
        /// <summary>
        /// Z հաշվետվություն (հերթափոխի փակում)
        /// </summary>
        Z = 2
    }

    #endregion    

    internal enum EcrActions : byte
    {
        [Description("ՀԴՄ օպերատորների և բաժինների ցանկի ստացում")]
        GetOperatorsAndDeps = 11,
        [Description("Օպերատորի մուտք:")]
        OperatorLogin = 12
    }

    internal enum EcrBaseActions : byte
    {
        [Description("Օպերատորի ելք")]
        LogoutOperator = 21,
        [Description("Կտրոնի տպում")]
        PrintReceiptTicket = 22,
        [Description("Վերջին կտրոնի կրկնօրինակի տպում")]
        PrintLatestTicket = 23,
        [Description("Վերադարձի կտրոնի տպում")]
        PrintReturnTicket = 24,
        [Description("ՀԴՄ հաշվետվությունների տպում")]
        PrintEcrReport = 25,
        [Description("Կտրոնի տվյալների ստացում")]
        GetTicketData = 26,
        [Description("Կտրոնի էջագլխի և էջատակի կարգավորում")]
        ManageHeaderAndFooter = 27,
        [Description("Կտրոնի էջագլխի Լոգո -ի կարգավորում")]
        ManageLogo = 28
    }

    /// <summary>
    /// Գործողության կոդեր. 1–16՝ ՀԴՄ արձանագրության կոդեր,
    /// 0 և 100-ից մեծ արժեքները՝ ECR.Services-ի ներքին կոդեր (ՀԴՄ-ին չեն ուղարկվում)
    /// </summary>
    public enum EcrExecuiteActions : byte
    {
        /// <summary>
        /// Ներքին. ծառայությունը միանում է ՀԴՄ-ին և պատասխանում Ok կամ NetworkConnectionError
        /// </summary>
        CheckEcrConnection = 202,
        /// <summary>
        /// Ներքին. ծառայության հետ կապի ստուգում (միշտ պատասխանում է Ok)
        /// </summary>
        CheckConnection = 201,
        /// <summary>
        /// Դատարկ կոդ. ծառայությունը պատասխան չի ուղարկում և փակում է կապը
        /// </summary>
        Zero = 0,
        /// <summary>
        /// Ներքին. օպերատորների ցանկ (ծառայությունը պատասխանում է 404՝ չի իրականացված)
        /// </summary>
        GetOperatorsList = 101,
        /// <summary>
        /// Ներքին. բաժինների ցանկ (ծառայությունը պատասխանում է 404՝ չի իրականացված)
        /// </summary>
        GetDepsList = 102,

        /// <summary>
        /// ՀԴՄ օպերատորների և բաժինների ցանկի ստացում
        /// </summary>
        [Description("ՀԴՄ օպերատորների և բաժինների ցանկի ստացում")]
        GetOperatorsAndDepList = 1,
        /// <summary>
        /// Օպերատորի մուտք (սեսիայի հաստատում)
        /// </summary>
        [Description("Օպերատորի մուտք (սեսիայի հաստատում)")]
        OperatorLogin = 2,
        /// <summary>
        /// Օպերատորի ելք (սեսիայի ընդհատում). ՀԴՄ-ն պատասխան չի ուղարկում
        /// </summary>
        [Description("Օպերատորի ելք (սեսիայի ընդհատում)")]
        LogoutOperator = 3,
        /// <summary>
        /// Կտրոնի տպում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Կտրոնի տպում (պահանջվում է ընթացիկ սեսիա)")]
        PrintReceiptTicket = 4,
        /// <summary>
        /// Վերջին կտրոնի կրկնօրինակի տպում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Վերջին կտրոնի կրկնօրինակի տպում (պահանջվում է ընթացիկ սեսիա)")]
        PrintLatestTicket = 5,
        /// <summary>
        /// Վերադարձի կտրոնի տպում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Վերադարձի կտրոնի տպում (պահանջվում է ընթացիկ սեսիա)")]
        PrintReturnTicket = 6,
        /// <summary>
        /// Կտրոնի էջագլխի և էջատակի կարգավորում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Կտրոնի էջագլխի և էջատակի կարգավորում (պահանջվում է ընթացիկ սեսիա)")]
        ManageHeaderAndFooter = 7,
        /// <summary>
        /// Կտրոնի էջագլխի լոգոյի կարգավորում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Կտրոնի էջագլխի Լոգո -ի կարգավորում (պահանջվում է ընթացիկ սեսիա)")]
        ManageLogo = 8,
        /// <summary>
        /// ՀԴՄ հաշվետվությունների տպում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("ՀԴՄ հաշվետվությունների տպում (պահանջվում է ընթացիկ սեսիա)")]
        PrintEcrReport = 9,
        /// <summary>
        /// Կտրոնի տվյալների ստացում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Կտրոնի տվյալների ստացում (պահանջվում է ընթացիկ սեսիա)")]
        GetReceiptData = 10,
        /// <summary>
        /// Կանխիկի մուտք կամ ելք (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Կանխիկի մուտք կանխիկի ելք (պահանջվում է ընթացիկ սեսիա)")]
        PrintCash = 11,
        /// <summary>
        /// Սարքի ամսաթվի և ժամի ստացում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Սարքի ամսաթվի և ժամի ստացում (պահանջվում է ընթացիկ սեսիա)")]
        GetEcrDateTime = 12,
        /// <summary>
        /// Կտրոնի ձևանմուշի տպում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("Կտրոնի ձևանմուշի տպում (պահանջվում է ընթացիկ սեսիա)")]
        PrintBlankTicket = 13,
        /// <summary>
        /// ՀԴՄ սարքի համաժամանակեցում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("ՀԴՄ սարքի համաժամանակեցում (պահանջվում է ընթացիկ սեսիա)")]
        SyncEcr = 14,
        /// <summary>
        /// ՀԴՄ սարքում առկա վճարային համակարգերի ցանկի ստացում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("ՀԴՄ սարքում առկա վճարային համակարգերի ցանկի ստացում (պահանջվում է ընթացիկ սեսիա)")]
        GetPaymentSystems = 15,
        /// <summary>
        /// eMark կոդի ստուգում (պահանջվում է ընթացիկ սեսիա)
        /// </summary>
        [Description("eMark կոդի ստուգում (պահանջվում է ընթացիկ սեսիա)")]
        CheckEmark = 16,

        /// <summary>
        /// Ներքին. X հաշվետվության տպում ծառայության միջոցով
        /// </summary>
        PrintReportX = 203,
        /// <summary>
        /// Ներքին. Z հաշվետվության տպում ծառայության միջոցով
        /// </summary>
        PrintReportZ = 204,
        /// <summary>
        /// Ներքին. կանխիկի մուտք (ծառայությունը պատասխանում է 404՝ չի իրականացված)
        /// </summary>
        CashIn = 211,
        /// <summary>
        /// Ներքին. կանխիկի ելք (ծառայությունը պատասխանում է 404՝ չի իրականացված)
        /// </summary>
        CashWithdrawal = 212
    }

    /// <summary>
    /// Կանխիկի գործողության ուղղությունը (4.5.8)
    /// </summary>
    public enum IsCashInEnum
    {
        /// <summary>
        /// Կանխիկի ելք
        /// </summary>
        CashWithdrawal = 0,
        /// <summary>
        /// Կանխիկի մուտք
        /// </summary>
        CashInReceipt = 1
    }

    /// <summary>
    /// Ապրանքի զեղչի տեսակը (արձանագրության discountType/additionalDiscountType արժեքները)
    /// </summary>
    public enum DiscountType
    {
        /// <summary>
        /// Տոկոսային զեղչ
        /// </summary>
        Persentage = 1,
        /// <summary>
        /// Գումարային զեղչ
        /// </summary>
        Amountal = 2,
        /// <summary>
        /// Զեղչ ընդհանուր գումարից
        /// </summary>
        Total = 4,
        /// <summary>
        /// Լրացուցիչ տոկոսային զեղչ
        /// </summary>
        AdditionalPersentage = 8,
        /// <summary>
        /// Լրացուցիչ գումարային զեղչ
        /// </summary>
        AdditionalAmount = 16
    }

    /// <summary>
    /// Կտրոնի տպման ռեժիմը (4.5.4-ի mode դաշտը)
    /// </summary>
    public enum InvoiceMode
    {
        /// <summary>
        /// Պարզ կտրոն՝ բաժնով, առանց ապրանքների
        /// </summary>
        SimpleMode = 1,
        /// <summary>
        /// Կտրոն ապրանքներով
        /// </summary>
        ProductMode = 2,
        /// <summary>
        /// Կանխավճարի կտրոն
        /// </summary>
        PrepaymentMode = 3
    }

    /// <summary>
    /// 4.6.3 Կտրոնի էջագլխի/էջատակի տողի հավասարեցում (ReceiptHeader.align դաշտի արժեքները)
    /// </summary>
    public enum ReceiptLineAlign
    {
        /// <summary>
        /// Ձախ
        /// </summary>
        Left = 1,
        /// <summary>
        /// Կենտրոն
        /// </summary>
        Center = 2,
        /// <summary>
        /// Աջ
        /// </summary>
        Right = 3
    }
}
