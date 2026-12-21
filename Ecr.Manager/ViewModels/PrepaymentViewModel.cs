using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using CashReg.Helper;
using CashReg.Managers;
using CashReg.Models;
using Ecr.Manager.Helpers;
using Ecr.Manager.Interfaces;

namespace Ecr.Manager.ViewModels
{
    /// <summary>
    /// Կանխավճարի կտրոնի պատուհանի ViewModel (4.5.4, mode = 3)
    /// </summary>
    public class PrepaymentViewModel : ViewModelBase
    {
        #region Internal property
        private const string Caption = "Կանխավճարի կտրոն";
        private readonly IEcrManager _ecrManager;
        private readonly bool _useExtPos;
        private readonly int? _paymentSystem;
        private string _cashAmount;
        private string _cardAmount;
        private string _partnerTin;
        #endregion Internal property

        #region Events
        /// <summary>
        /// Պատուհանը պետք է փակվի (կտրոնը տպվել է)։
        /// Ստուգման կամ ՀԴՄ-ի սխալի դեպքում չի կանչվում, որպեսզի մուտքագրածը չկորչի։
        /// </summary>
        public event EventHandler CloseRequested;
        #endregion Events

        #region External properties
        /// <summary>
        /// Առձեռն վճարվող գումար (խմբագրվող)
        /// </summary>
        public string CashAmount { get => _cashAmount; set { _cashAmount = value; RaisePropertyChanged(() => CashAmount); RaisePropertyChanged(() => Total); } }

        /// <summary>
        /// Անկանխիկ վճարվող գումար (խմբագրվող)
        /// </summary>
        public string CardAmount { get => _cardAmount; set { _cardAmount = value; RaisePropertyChanged(() => CardAmount); RaisePropertyChanged(() => Total); } }

        /// <summary>
        /// Գնորդի ՀՎՀՀ (8 թվանշան) կամ դատարկ
        /// </summary>
        public string PartnerTin { get => _partnerTin; set { _partnerTin = value; RaisePropertyChanged(() => PartnerTin); } }

        /// <summary>
        /// Կանխավճարի ընդհանուր գումարը (անվավեր մուտքագրումը հաշվվում է 0)
        /// </summary>
        public double Total
        {
            get
            {
                var cash = ReturnReceiptManager.ParseNumber(CashAmount) ?? 0;
                var card = ReturnReceiptManager.ParseNumber(CardAmount) ?? 0;
                return Math.Round(Math.Max(cash, 0) + Math.Max(card, 0), 2);
            }
        }

        /// <summary>
        /// ՀԴՄ-ի պատասխանը, null՝ եթե կտրոն չի տպվել
        /// </summary>
        public ResponseReceiptModel Response { get; private set; }

        /// <summary>
        /// Վերջին տպման փորձի արդյունքը, null՝ եթե տպում չի փորձվել
        /// </summary>
        public EcrResponse Result { get; private set; }
        #endregion External properties

        /// <param name="ecrManager">ՀԴՄ մենեջեր, որով տպվում է կտրոնը</param>
        /// <param name="partnerTin">Գնորդի ՀՎՀՀ՝ նախապես լրացնելու համար կամ null</param>
        /// <param name="useExtPos">Անկանխիկ վճարման համար օգտագործվում է արտաքին POS տերմինալ</param>
        /// <param name="paymentSystem">Վճարային համակարգի կոդը կամ null (null-ի դեպքում ընտրվում է տպելիս)</param>
        public PrepaymentViewModel(IEcrManager ecrManager, string partnerTin = null, bool useExtPos = false, int? paymentSystem = null)
        {
            _ecrManager = ecrManager;
            _useExtPos = useExtPos;
            _paymentSystem = paymentSystem;
            PartnerTin = partnerTin;
            // CanExecute-ում թվեր չենք ստուգում. սխալ մուտքագրումը ցուցադրվում է «Տպել» սեղմելիս
            PrintCommand = new RelayCommand(OnPrint, o => _ecrManager != null);
        }

        #region Internal methods
        private void OnPrint(object obj)
        {
            EcrPaid paid;
            string partnerTin;
            string validationError;
            if (!TryBuildPaid(out paid, out partnerTin, out validationError))
            {
                // Պատուհանը մնում է բաց, որ օգտվողը ուղղի մուտքագրածը
                MessageManager.ShowMessage(validationError, Caption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                Response = _ecrManager.PrintPrepaymentTicket(paid, partnerTin);
                Result = _ecrManager.Result;
            }
            catch (Exception ex)
            {
                MessageManager.ShowMessage(ex.Message, "Կանխավճարի կտրոնի տպման սխալ", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (Response == null)
            {
                // Վճարային համակարգի ընտրության սխալը EcrManager-ն արդեն ցուցադրել է (Result-ը այդ դեպքում Ok է)
                if (Result != null && Result.Code != EcrResponse.ResponseCodes.Ok)
                {
                    MessageManager.ShowMessage(Result.Description, Caption, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                return;
            }

            MessageManager.ShowMessage(Result != null ? Result.Description : string.Empty, Caption, MessageBoxButton.OK, MessageBoxImage.Information);
            var handler = CloseRequested;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        /// <summary>
        /// Կարդում և ստուգում է մուտքագրածը. գումարները ոչ բացասական են, ընդհանուրը՝ դրական,
        /// ՀՎՀՀ-ն 8 թվանշան է կամ դատարկ, իսկ ՀՎՀՀ-ի դեպքում կանխիկ վճարում չկա։
        /// </summary>
        private bool TryBuildPaid(out EcrPaid paid, out string partnerTin, out string error)
        {
            paid = null;
            partnerTin = null;
            double cash, card;
            if (!TryReadAmount(CashAmount, "Առձեռն", out cash, out error)
                || !TryReadAmount(CardAmount, "Անկանխիկ", out card, out error))
            {
                return false;
            }
            if (cash + card <= 0)
            {
                error = "Կանխավճարի գումարը պետք է լինի մեծ 0-ից:";
                return false;
            }

            var tin = PartnerTin != null ? PartnerTin.Trim() : null;
            if (!string.IsNullOrEmpty(tin))
            {
                if (tin.Length != 8 || !tin.All(char.IsDigit))
                {
                    error = string.Format("Գնորդի ՀՎՀՀ-ն ({0}) պետք է լինի 8 թվանշան:", tin);
                    return false;
                }
                if (cash > 0)
                {
                    error = "Իրավաբանական անձանց կանխիկ վաճառքն արգելված է: Գնորդի ՀՎՀՀ-ի դեպքում վճարումը պետք է լինի անկանխիկ:";
                    return false;
                }
                partnerTin = tin;
            }

            paid = new EcrPaid { PaidAmount = cash, PaidAmountCard = card, UseExtPos = _useExtPos, PaymentSystem = _paymentSystem };
            return true;
        }

        private static bool TryReadAmount(string value, string name, out double amount, out string error)
        {
            error = null;
            amount = 0;
            if (string.IsNullOrWhiteSpace(value)) return true;
            var parsed = ReturnReceiptManager.ParseNumber(value);
            if (parsed == null || parsed.Value < 0)
            {
                error = string.Format("{0} վճարվող գումարը ({1}) անվավեր է:", name, value);
                return false;
            }
            amount = parsed.Value;
            return true;
        }
        #endregion Internal methods

        #region Commands
        public ICommand PrintCommand { get; private set; }
        #endregion Commands
    }
}
