using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Models;

namespace CashReg.Managers
{
    /// <summary>
    /// ՀԴՄ կտրոնի վերադարձի կանոնները (4.5.6, 4.5.7)։
    /// Արձանագրությունը RequestsManager-ում է, այստեղ՝ մասնակի վերադարձի ստուգումն ու գումարների հաշվարկը,
    /// որոնք կիրառվում են և՛ վերադարձի պատուհանի, և՛ արտաքին ծրագրերի (EsMarket) համար։
    /// </summary>
    public class ReturnReceiptManager : RequestsManager
    {
        #region Constants
        /// <summary>
        /// Գումարների համեմատման թույլատրելի շեղում (կլորացում)
        /// </summary>
        public const double AmountTolerance = 0.01;
        /// <summary>
        /// 4.5.6-ի պատասխանի saleType-ը կանխավճարի կտրոնի համար
        /// </summary>
        public const string PrepaymentSaleType = "3";
        #endregion Constants

        #region Contructors
        /// <summary>
        /// Ստեղծում է վերադարձի մենեջերը
        /// </summary>
        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="errorCallBack">Callback ՀԴՄ սխալների համար</param>
        /// <param name="exceptionCallBack">Callback ներքին սխալների համար</param>
        public ReturnReceiptManager(IEcrSettings ecrSettings, Action<string> errorCallBack, Action<string> exceptionCallBack)
            : base(ecrSettings, errorCallBack, exceptionCallBack)
        {
        }
        #endregion Constructors

        #region External methods

        /// <summary>
        /// 4.5.7 Մասնակի վերադարձ ստուգումով.
        /// կտրոնը կրկին ստացվում է ՀԴՄ-ից (4.5.6), ստուգվում է ValidateReturn-ով և միայն հետո ուղարկվում։
        /// Ստուգման սխալի դեպքում ՀԴՄ-ին հարցում չի ուղարկվում, Response = EcrRequestException, սխալը՝ callback-ով։
        /// </summary>
        /// <param name="returnTicketValue">Վերադարձվող կտրոնի համար</param>
        /// <param name="returnItemsList">Վերադարձվող ապրանքներ</param>
        /// <param name="paid">Վերադարձվող գումարներ</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <returns></returns>
        public ResponseReceiptModel PrintPartialReturnReceipt(int returnTicketValue, IEcrReturnItem[] returnItemsList, EcrPaid paid, string crn)
        {
            return PrintPartialReturnReceipt(returnTicketValue, returnItemsList, paid, crn, null);
        }

        /// <summary>
        /// 4.5.7 Մասնակի վերադարձ ստուգումով.
        /// եթե ticket-ը փոխանցված է (նույն կտրոնի համարով և crn-ով արդեն ստացված 4.5.6-ի պատասխանը), ստուգումն արվում է դրանով՝ առանց լրացուցիչ հարցման,
        /// հակառակ դեպքում կտրոնը ստացվում է ՀԴՄ-ից (4.5.6)։
        /// Ստուգման սխալի դեպքում ՀԴՄ-ին հարցում չի ուղարկվում, Response = EcrRequestException, սխալը՝ callback-ով։
        /// </summary>
        /// <param name="returnTicketValue">Վերադարձվող կտրոնի համար</param>
        /// <param name="returnItemsList">Վերադարձվող ապրանքներ</param>
        /// <param name="paid">Վերադարձվող գումարներ</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <param name="ticket">Արդեն ստացված վերադարձվող կտրոնը, null՝ ստանալ ՀԴՄ-ից</param>
        /// <returns></returns>
        public ResponseReceiptModel PrintPartialReturnReceipt(int returnTicketValue, IEcrReturnItem[] returnItemsList, EcrPaid paid, string crn, IReturnReceiptResponseModel ticket)
        {
            if (ticket == null)
            {
                var ticketCrn = string.IsNullOrEmpty(crn) ? Crn : crn;
                ticket = GetReturnReceipt(returnTicketValue.ToString(CultureInfo.InvariantCulture), ticketCrn);
                if (ticket == null)
                {
                    // Response-ը դրված է GetReturnReceipt-ում
                    return null;
                }
            }

            string error;
            if (!ValidateReturn(ticket, returnItemsList, paid, out error))
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "PrintReturnReceipt: " + error);
                return null;
            }

            var response = PrintReturnReceipt(returnTicketValue, returnItemsList, paid, crn);
            if (response == null && EcrLogger.IsEnabled)
            {
                // Հարցումն արդեն լոգում է (SendReturnReceiptRequest). կտրոնի տվյալներով կարելի է ստուգել գումարներն ու քանակները
                OnLog("Վերադարձվող կտրոն (4.5.6): " + EcrJsonConverters.SerializeObect(ticket));
            }
            return response;
        }

        /// <summary>
        /// 4.5.7 Կանխավճարի կտրոնի վերադարձ ստուգումով.
        /// եթե ticket-ը փոխանցված է (նույն կտրոնի համարով և crn-ով արդեն ստացված 4.5.6-ի պատասխանը), ստուգումն արվում է դրանով,
        /// հակառակ դեպքում կտրոնը ստացվում է ՀԴՄ-ից (4.5.6)։ Վերադարձվող կտրոնի համարը վերցվում է ticket.rseq-ից։
        /// Ստուգման սխալի դեպքում ՀԴՄ-ին հարցում չի ուղարկվում, Response = EcrRequestException, սխալը՝ callback-ով։
        /// </summary>
        /// <param name="returnTicketValue">Վերադարձվող կանխավճարի կտրոնի համար</param>
        /// <param name="cash">Վերադարձվող կանխիկ գումար</param>
        /// <param name="card">Վերադարձվող անկանխիկ գումար</param>
        /// <param name="crn">Վերադարձվող կտրոնը տպած ՀԴՄ-ի գրանցման համար, null/դատարկ՝ կարգավորումների Crn</param>
        /// <param name="ticket">Արդեն ստացված վերադարձվող կտրոնը, null՝ ստանալ ՀԴՄ-ից</param>
        /// <returns>ՀԴՄ-ի պատասխանը կամ null՝ սխալի դեպքում</returns>
        /// <remarks>cash-ը և card-ը երկուսն էլ null՝ ամբողջական վերադարձ</remarks>
        public ResponseReceiptModel PrintPrepaymentReturnReceipt(int returnTicketValue, double? cash, double? card, string crn, IReturnReceiptResponseModel ticket)
        {
            if (ticket == null)
            {
                var ticketCrn = string.IsNullOrEmpty(crn) ? Crn : crn;
                ticket = GetReturnReceipt(returnTicketValue.ToString(CultureInfo.InvariantCulture), ticketCrn);
                if (ticket == null)
                {
                    // Response-ը դրված է GetReturnReceipt-ում
                    return null;
                }
            }

            string error;
            if (!ValidatePrepaymentReturn(ticket, cash, card, out error))
            {
                Response = new EcrResponse(EcrResponse.ResponseCodes.EcrRequestException);
                SendError(Response.Code, "PrintPrepaymentReturnReceipt: " + error);
                return null;
            }

            return PrintPrepaymentReturnReceipt((int)ticket.rseq, cash, card, crn);
        }

        /// <summary>
        /// Կարդում է թիվը առանց exception-ի ("," կամ "." բաժանիչով)։ Անվավեր արժեքի դեպքում՝ null։
        /// </summary>
        public static double? ParseNumber(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            double result;
            return double.TryParse(value.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out result) ? result : (double?)null;
        }

        /// <summary>
        /// Կտրոնի տողի վերադարձվող արժեքը՝ tt / qty × quantity (tt-ն ներառում է զեղչը)։
        /// tt-ի բացակայության դեպքում՝ p × quantity։ null՝ եթե հնարավոր չէ հաշվել։
        /// </summary>
        public static double? GetReturnAmount(TotalModel line, double? quantity)
        {
            if (line == null || quantity == null || quantity.Value <= 0) return null;
            var originalQuantity = ParseNumber(line.qty);
            var lineTotal = ParseNumber(line.tt);
            if (lineTotal != null && originalQuantity != null && originalQuantity.Value > 0)
                return lineTotal.Value / originalQuantity.Value * quantity.Value;
            var price = ParseNumber(line.p);
            return price != null ? price.Value * quantity.Value : (double?)null;
        }

        /// <summary>
        /// Բաշխում է վերադարձվող գումարը.
        /// նախ քարտին (մինչև կտրոնի card), հետո կանխիկին (մինչև cash), հետո կանխավճարին (մինչև ppu),
        /// մնացորդը (եթե կա)՝ կանխիկին։
        /// </summary>
        public static ReturnAmounts SplitCardFirst(double total, IReturnReceiptResponseModel ticket)
        {
            var remaining = Math.Round(Math.Max(total, 0), 2);
            var result = new ReturnAmounts { Total = remaining };
            if (ticket == null)
            {
                result.Cash = remaining;
                return result;
            }

            result.Card = Math.Round(Math.Min(remaining, Math.Max(ParseNumber(ticket.card) ?? 0, 0)), 2);
            remaining = Math.Round(remaining - result.Card, 2);
            result.Cash = Math.Round(Math.Min(remaining, Math.Max(ParseNumber(ticket.cash) ?? 0, 0)), 2);
            remaining = Math.Round(remaining - result.Cash, 2);
            result.PrePayment = Math.Round(Math.Min(remaining, Math.Max(ParseNumber(ticket.ppu) ?? 0, 0)), 2);
            remaining = Math.Round(remaining - result.PrePayment, 2);
            result.Cash = Math.Round(result.Cash + remaining, 2);
            return result;
        }

        /// <summary>
        /// Վերադարձվող ապրանքների ընդհանուր արժեքը (կլորացված մինչև 2 նիշ)։ Անհայտ rpid-ները չեն հաշվվում։
        /// </summary>
        public static double GetReturnTotal(IReturnReceiptResponseModel ticket, IEnumerable<IEcrReturnItem> returnItems)
        {
            if (ticket == null || ticket.totals == null || returnItems == null) return 0;
            double total = 0;
            foreach (var item in returnItems.Where(i => i != null))
            {
                var line = FindLine(ticket, item.RpId);
                total += GetReturnAmount(line, item.Quantity) ?? 0;
            }
            return Math.Round(total, 2);
        }

        /// <summary>
        /// Մասնակի վերադարձի ստուգում կտրոնի տվյալների նկատմամբ.
        /// առնվազն մեկ ապրանք, rpid-ը կա կտրոնում, 0 &lt; քանակ ≤ կտրոնի քանակ (նույն rpid-ի քանակները գումարվում են),
        /// գումարները բացասական չեն, և կանխիկ + քարտ + կանխավճար = ապրանքների արժեք (±AmountTolerance)։
        /// </summary>
        public static bool ValidateReturn(IReturnReceiptResponseModel ticket, IEcrReturnItem[] returnItems, IEcrPaid paid, out string error)
        {
            error = null;
            if (ticket == null)
            {
                error = "Վերադարձվող կտրոնի տվյալները բացակայում են:";
                return false;
            }
            if (ticket.totals == null || ticket.totals.Length == 0)
            {
                error = "Կտրոնը ապրանքներ չունի, մասնակի վերադարձ հնարավոր չէ:";
                return false;
            }
            if (returnItems == null || returnItems.All(i => i == null))
            {
                error = "Որևէ ապրանք ընտրված չէ:";
                return false;
            }

            foreach (var group in returnItems.Where(i => i != null).GroupBy(i => i.RpId))
            {
                var line = FindLine(ticket, group.Key);
                if (line == null)
                {
                    error = string.Format("Կտրոնում {0} համարով ապրանքի տող չկա:", group.Key);
                    return false;
                }
                if (group.Any(i => double.IsNaN(i.Quantity) || i.Quantity <= 0))
                {
                    error = string.Format("«{0}» ապրանքի վերադարձվող քանակը պետք է լինի 0-ից մեծ թիվ:", line.gn);
                    return false;
                }
                var quantity = group.Sum(i => i.Quantity);
                var originalQuantity = ParseNumber(line.qty);
                if (originalQuantity == null || quantity > originalQuantity.Value)
                {
                    error = string.Format("«{0}» ապրանքի վերադարձվող քանակը ({1}) գերազանցում է կտրոնի քանակը ({2}):", line.gn, FormatNumber(quantity), line.qty);
                    return false;
                }
                if (GetReturnAmount(line, quantity) == null)
                {
                    error = string.Format("«{0}» ապրանքի արժեքը հնարավոր չէ հաշվել:", line.gn);
                    return false;
                }
            }

            var cash = paid != null ? paid.PaidAmount ?? 0 : 0;
            var card = paid != null ? paid.PaidAmountCard ?? 0 : 0;
            var prePayment = paid != null ? paid.PrePaymentAmount ?? 0 : 0;
            if (cash < 0 || card < 0 || prePayment < 0)
            {
                error = "Վերադարձվող գումարը չի կարող լինել բացասական:";
                return false;
            }

            var total = GetReturnTotal(ticket, returnItems);
            var sum = cash + card + prePayment;
            if (Math.Abs(sum - total) > AmountTolerance)
            {
                error = string.Format("Վերադարձվող գումարների հանրագումարը ({0}) չի համապատասխանում ընտրված ապրանքների արժեքին ({1}):", FormatNumber(sum), FormatNumber(total));
                return false;
            }
            return true;
        }

        /// <summary>
        /// Կանխավճարի վերադարձի ստուգում կտրոնի տվյալների նկատմամբ.
        /// կտրոնը կանխավճարի է (saleType = 3), գումարները բացասական չեն, իրենց հանրագումարը 0-ից մեծ է,
        /// կանխիկը ≤ կտրոնի cash, անկանխիկը ≤ կտրոնի card (±AmountTolerance)։
        /// cash-ը և card-ը երկուսն էլ null՝ ամբողջական վերադարձ (ստուգվում է միայն կտրոնի տեսակը)։
        /// Կանխավճարի արդեն օգտագործված մասը DLL-ը չգիտի. ավելորդ գումարը կմերժի ՀԴՄ-ն։
        /// </summary>
        public static bool ValidatePrepaymentReturn(IReturnReceiptResponseModel ticket, double? cash, double? card, out string error)
        {
            error = null;
            if (ticket == null)
            {
                error = "Վերադարձվող կտրոնի տվյալները բացակայում են:";
                return false;
            }
            if (!IsPrepaymentTicket(ticket))
            {
                error = "Կտրոնը կանխավճարի կտրոն չէ:";
                return false;
            }
            if (cash == null && card == null)
            {
                return true;
            }

            var cashValue = cash ?? 0;
            var cardValue = card ?? 0;
            if (double.IsNaN(cashValue) || double.IsNaN(cardValue) || cashValue < 0 || cardValue < 0)
            {
                error = "Վերադարձվող գումարը չի կարող լինել բացասական:";
                return false;
            }
            if (cashValue + cardValue <= 0)
            {
                error = "Վերադարձվող գումարը պետք է լինի 0-ից մեծ:";
                return false;
            }

            var ticketCash = Math.Max(ParseNumber(ticket.cash) ?? 0, 0);
            var ticketCard = Math.Max(ParseNumber(ticket.card) ?? 0, 0);
            if (cashValue - ticketCash > AmountTolerance)
            {
                error = string.Format("Վերադարձվող կանխիկ գումարը ({0}) գերազանցում է կտրոնի կանխիկ գումարը ({1}):", FormatNumber(cashValue), FormatNumber(ticketCash));
                return false;
            }
            if (cardValue - ticketCard > AmountTolerance)
            {
                error = string.Format("Վերադարձվող անկանխիկ գումարը ({0}) գերազանցում է կտրոնի անկանխիկ գումարը ({1}):", FormatNumber(cardValue), FormatNumber(ticketCard));
                return false;
            }
            return true;
        }

        /// <summary>
        /// true, եթե 4.5.6-ով ստացված կտրոնը կանխավճարի կտրոն է (saleType = 3)
        /// </summary>
        public static bool IsPrepaymentTicket(IReturnReceiptResponseModel ticket)
        {
            return ticket != null && ticket.saleType != null && ticket.saleType.Trim() == PrepaymentSaleType;
        }

        /// <summary>
        /// Թվի ձևաչափում մինչև 2 նիշ (InvariantCulture)
        /// </summary>
        public static string FormatNumber(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
        #endregion External methods

        #region Internal methods
        private static TotalModel FindLine(IReturnReceiptResponseModel ticket, long rpId)
        {
            if (ticket == null || ticket.totals == null) return null;
            return ticket.totals.FirstOrDefault(t =>
            {
                long id;
                return t != null && long.TryParse(t.rpid, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id == rpId;
            });
        }
        #endregion Internal methods
    }

    /// <summary>
    /// Վերադարձվող գումարի բաշխումը
    /// </summary>
    public class ReturnAmounts
    {
        /// <summary>
        /// Վերադարձվող ընդհանուր գումարը
        /// </summary>
        public double Total { get; set; }
        /// <summary>
        /// Անկանխիկ վերադարձվող մասը
        /// </summary>
        public double Card { get; set; }
        /// <summary>
        /// Կանխիկ վերադարձվող մասը
        /// </summary>
        public double Cash { get; set; }
        /// <summary>
        /// Կանխավճարից (ppu) վերադարձվող մասը
        /// </summary>
        public double PrePayment { get; set; }
    }
}
