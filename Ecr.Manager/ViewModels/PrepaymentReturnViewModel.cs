using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using CashReg.Adapters;
using CashReg.Helper;
using CashReg.Interfaces;
using CashReg.Managers;
using CashReg.Models;
using Ecr.Manager.Helpers;

namespace Ecr.Manager.ViewModels
{
    /// <summary>
    /// Կանխավճարի կտրոնի վերադարձի պատուհանի ViewModel (4.5.6 + 4.5.7)։
    /// Կտրոնը բեռնվում է համարով և CRN-ով, ցուցադրվում են նրա կանխիկ և անկանխիկ գումարները,
    /// իսկ վերադարձվող գումարները նախապես լրացվում են ամբողջ գումարով և կարող են փոխվել։
    /// </summary>
    public class PrepaymentReturnViewModel : ViewModelBase
    {
        #region Internal property
        private const string Caption = "Կանխավճարի վերադարձ";
        private readonly IEcrSettings _ecrSettings;
        private string _receiptId;
        private string _crn;
        private string _cashAmount;
        private string _cardAmount;
        private IReturnReceiptResponseModel _ticketData;
        // CRN-ը, որով կտրոնը բեռնվել է (4.5.6)։ Վերադարձը (4.5.7) ուղարկվում է նույն CRN-ով
        private string _loadedCrn;
        // true, եթե ընթացիկ գործողության ընթացքում սխալն արդեն ցուցադրվել է callback-ով
        private bool _errorReported;
        #endregion Internal property

        #region Events
        /// <summary>
        /// Պատուհանը պետք է փակվի (վերադարձը կատարվել է)։
        /// Ստուգման կամ ՀԴՄ-ի սխալի դեպքում չի կանչվում, որպեսզի մուտքագրածը չկորչի։
        /// </summary>
        public event EventHandler CloseRequested;
        #endregion Events

        #region External properties
        /// <summary>
        /// Վերադարձվող կանխավճարի կտրոնի համար։ Փոփոխության դեպքում բեռնված կտրոնը մաքրվում է։
        /// </summary>
        public string ReceiptId { get => _receiptId; set { _receiptId = value; TicketData = null; RaisePropertyChanged(() => ReceiptId); RaisePropertyChanged(() => CanLoad); } }

        /// <summary>
        /// Կտրոնը տպած ՀԴՄ-ի գրանցման համար։ Լրացվում է կարգավորումներից, կարելի է փոխել ձեռքով։
        /// Փոփոխության դեպքում բեռնված կտրոնը մաքրվում է։
        /// </summary>
        public string Crn { get => _crn; set { _crn = value; TicketData = null; RaisePropertyChanged(() => Crn); RaisePropertyChanged(() => CanLoad); } }

        /// <summary>
        /// Վերադարձվող կանխիկ գումար (խմբագրվող)
        /// </summary>
        public string CashAmount { get => _cashAmount; set { _cashAmount = value; RaisePropertyChanged(() => CashAmount); RaisePropertyChanged(() => ReturnTotal); } }

        /// <summary>
        /// Վերադարձվող անկանխիկ գումար (խմբագրվող)
        /// </summary>
        public string CardAmount { get => _cardAmount; set { _cardAmount = value; RaisePropertyChanged(() => CardAmount); RaisePropertyChanged(() => ReturnTotal); } }

        /// <summary>
        /// Բեռնված կանխավճարի կտրոնը, null՝ եթե բեռնված չէ
        /// </summary>
        public IReturnReceiptResponseModel TicketData
        {
            get => _ticketData;
            private set
            {
                _ticketData = value;
                if (value == null) _loadedCrn = null;
                RaisePropertyChanged(() => TicketData);
                RaisePropertyChanged(() => HasTicketData);
                RaisePropertyChanged(() => TicketTotal);
                RaisePropertyChanged(() => TicketCash);
                RaisePropertyChanged(() => TicketCard);
            }
        }

        public bool HasTicketData { get => TicketData != null; }
        public bool CanLoad { get => !string.IsNullOrWhiteSpace(ReceiptId) && !string.IsNullOrWhiteSpace(Crn); }

        /// <summary>
        /// Կտրոնի ընդհանուր գումարը (ta)
        /// </summary>
        public double TicketTotal { get => TicketData != null ? ReturnReceiptManager.ParseNumber(TicketData.ta) ?? 0 : 0; }

        /// <summary>
        /// Կտրոնի կանխիկ վճարված գումարը (cash)
        /// </summary>
        public double TicketCash { get => TicketData != null ? Math.Max(ReturnReceiptManager.ParseNumber(TicketData.cash) ?? 0, 0) : 0; }

        /// <summary>
        /// Կտրոնի անկանխիկ վճարված գումարը (card)
        /// </summary>
        public double TicketCard { get => TicketData != null ? Math.Max(ReturnReceiptManager.ParseNumber(TicketData.card) ?? 0, 0) : 0; }

        /// <summary>
        /// Վերադարձվող ընդհանուր գումարը (անվավեր մուտքագրումը հաշվվում է 0)
        /// </summary>
        public double ReturnTotal
        {
            get
            {
                var cash = ReturnReceiptManager.ParseNumber(CashAmount) ?? 0;
                var card = ReturnReceiptManager.ParseNumber(CardAmount) ?? 0;
                return Math.Round(Math.Max(cash, 0) + Math.Max(card, 0), 2);
            }
        }

        /// <summary>
        /// ՀԴՄ-ի պատասխանը, null՝ եթե վերադարձ չի կատարվել
        /// </summary>
        public ResponseReceiptModel Response { get; private set; }

        /// <summary>
        /// Վերջին վերադարձի փորձի արդյունքը, null՝ եթե վերադարձ չի փորձվել
        /// </summary>
        public EcrResponse Result { get; private set; }
        #endregion External properties

        /// <param name="ecrSettings">ՀԴՄ կարգավորումներ</param>
        /// <param name="crn">ՀԴՄ-ի գրանցման համարը՝ նախապես լրացնելու համար (ինչպես կտրոնի վերադարձի պատուհանում)</param>
        /// <param name="ticketNumber">Կտրոնի համարը՝ նախապես լրացնելու համար կամ null</param>
        public PrepaymentReturnViewModel(IEcrSettings ecrSettings, string crn, int? ticketNumber = null)
        {
            _ecrSettings = ecrSettings;
            Crn = crn;
            ReceiptId = ticketNumber != null ? ticketNumber.Value.ToString(CultureInfo.InvariantCulture) : null;
            LoadCommand = new RelayCommand(OnLoad, o => CanLoad);
            // CanExecute-ում թվեր չենք ստուգում. սխալ մուտքագրումը ցուցադրվում է «Վերադարձնել» սեղմելիս
            ReturnCommand = new RelayCommand(OnReturn, o => TicketData != null);
        }

        #region Internal methods
        private void OnError(string message)
        {
            _errorReported = true;
            MessageManager.ShowMessage(message, Caption, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void OnException(Exception ex)
        {
            OnError(ex.Message);
        }

        private void OnLoad(object obj)
        {
            TicketData = null;
            CashAmount = CardAmount = null;
            _errorReported = false;
            var receiptId = ReceiptId != null ? ReceiptId.Trim() : null;
            var crn = Crn != null ? Crn.Trim() : null;

            EcrReturnTicketAdapter adapter = null;
            ReturnReceiptResponseModel ticket = null;
            string result = string.Empty;
            try
            {
                adapter = new EcrReturnTicketAdapter(_ecrSettings, OnError, OnException);
                ticket = adapter.GetReceiptReturnTicket(receiptId, crn);
            }
            catch (Exception ex)
            {
                MessageManager.ShowMessage(ex.Message, Caption, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            finally
            {
                if (adapter != null)
                {
                    result = adapter.Result != null ? adapter.Result.Description : string.Empty;
                    adapter.Dispose();
                }
            }

            if (ticket == null)
            {
                // Սխալն արդեն ցուցադրվել է callback-ով՝ կրկին չենք ցուցադրում
                if (!_errorReported)
                {
                    MessageManager.ShowMessage(result, Caption, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                return;
            }
            if (!ReturnReceiptManager.IsPrepaymentTicket(ticket))
            {
                MessageManager.ShowMessage(string.Format("{0} համարով կտրոնը կանխավճարի կտրոն չէ:", receiptId), Caption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            TicketData = ticket;
            _loadedCrn = crn;
            // Նախապես լրացվում է ամբողջ գումարը. օգտվողը կարող է այն փոքրացնել
            CashAmount = ReturnReceiptManager.FormatNumber(TicketCash);
            CardAmount = ReturnReceiptManager.FormatNumber(TicketCard);
        }

        private void OnReturn(object obj)
        {
            if (TicketData == null) return;

            double cash, card;
            string validationError;
            if (!TryReadAmount(CashAmount, "Կանխիկ", out cash, out validationError)
                || !TryReadAmount(CardAmount, "Անկանխիկ", out card, out validationError)
                || !ReturnReceiptManager.ValidatePrepaymentReturn(TicketData, cash, card, out validationError))
            {
                // Պատուհանը մնում է բաց, որ օգտվողը ուղղի մուտքագրածը
                MessageManager.ShowMessage(validationError, Caption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Եթե գումարները չեն փոխվել, ուղարկվում է ամբողջական վերադարձ (առանց գումարների)
            var isFullReturn = Math.Abs(cash - TicketCash) <= ReturnReceiptManager.AmountTolerance
                               && Math.Abs(card - TicketCard) <= ReturnReceiptManager.AmountTolerance;

            _errorReported = false;
            EcrReturnTicketAdapter adapter = null;
            try
            {
                adapter = new EcrReturnTicketAdapter(_ecrSettings, OnError, OnException);
                // Կտրոնն արդեն բեռնված և ստուգված է՝ փոխանցում ենք, որ 4.5.6-ը կրկին չուղարկվի
                Response = adapter.PrintPrepaymentReturnTicket((int)TicketData.rseq,
                    isFullReturn ? (double?)null : cash,
                    isFullReturn ? (double?)null : card,
                    _loadedCrn, TicketData);
                Result = adapter.Result;
            }
            catch (Exception ex)
            {
                MessageManager.ShowMessage(ex.Message, "Կանխավճարի վերադարձի սխալ", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            finally
            {
                if (adapter != null) adapter.Dispose();
            }

            if (Response == null)
            {
                // Սխալն արդեն ցուցադրվել է callback-ով՝ կրկին չենք ցուցադրում
                if (!_errorReported)
                {
                    MessageManager.ShowMessage(Result != null ? Result.Description : string.Empty, Caption, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                return;
            }

            MessageManager.ShowMessage(Result != null ? Result.Description : string.Empty, Caption, MessageBoxButton.OK, MessageBoxImage.Information);
            var handler = CloseRequested;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private static bool TryReadAmount(string value, string name, out double amount, out string error)
        {
            error = null;
            amount = 0;
            if (string.IsNullOrWhiteSpace(value)) return true;
            var parsed = ReturnReceiptManager.ParseNumber(value);
            if (parsed == null || parsed.Value < 0)
            {
                error = string.Format("{0} վերադարձվող գումարը ({1}) անվավեր է:", name, value);
                return false;
            }
            amount = parsed.Value;
            return true;
        }
        #endregion Internal methods

        #region Commands
        public ICommand LoadCommand { get; private set; }
        public ICommand ReturnCommand { get; private set; }
        #endregion Commands
    }
}
