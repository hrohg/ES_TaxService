using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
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
    public class ReturnTicketViewModel : ViewModelBase
    {
        #region Internal property
        private bool _isReturnPartly;
        private string crn;
        private string receiptId;
        private IEcrSettings EcrSettings;
        private EcrReturnTicketAdapter adapter;
        // true, եթե ընթացիկ գործողության ընթացքում սխալն արդեն ցուցադրվել է callback-ով
        private bool _errorReported;
        // Կտրոնի համարը և CRN-ը, որոնցով կտրոնը բեռնվել է (4.5.6)։ Վերադարձը (4.5.7) ուղարկվում է նույն արժեքներով,
        // նույնիսկ եթե օգտվողը բեռնելուց հետո փոխել է CRN դաշտը
        private string _loadedReceiptId;
        private string _loadedCrn;
        private double _returnTotal;
        private string _cashAmount;
        private string _cardAmount;
        private string _prePaymentAmount;
        #endregion Internal property

        #region Events
        /// <summary>
        /// Պատուհանը պետք է փակվի (վերադարձի հարցումն ուղարկվել է)։
        /// Ստուգման սխալի դեպքում չի կանչվում, որպեսզի մուտքագրածը չկորչի։
        /// </summary>
        public event EventHandler CloseRequested;
        #endregion Events

        #region Expernal properties
        public string ReceiptId
        {
            get => receiptId; set
            {
                receiptId = value;
                TicketData = null;
                TicketProductDatas.Clear();
                RaisePropertyChanged(() => IsActive);
            }
        }
        public string Crn { get => crn; set { crn = value; RaisePropertyChanged(() => IsActive); } }

        public bool IsReturnPartly
        {
            get => _isReturnPartly; set
            {
                _isReturnPartly = value;
                RaisePropertyChanged(() => IsReturnPartly);
                RecalculateAmounts();
            }
        }

        /// <summary>
        /// Ընտրված ապրանքների վերադարձվող արժեքը (tt / qty × վերադարձվող քանակ)
        /// </summary>
        public double ReturnTotal
        {
            get => _returnTotal; private set
            {
                _returnTotal = value;
                RaisePropertyChanged(() => ReturnTotal);
            }
        }

        /// <summary>
        /// Առձեռն վերադարձվող գումար (խմբագրվող)
        /// </summary>
        public string CashAmount { get => _cashAmount; set { _cashAmount = value; RaisePropertyChanged(() => CashAmount); } }

        /// <summary>
        /// Անկանխիկ վերադարձվող գումար (խմբագրվող)
        /// </summary>
        public string CardAmount { get => _cardAmount; set { _cardAmount = value; RaisePropertyChanged(() => CardAmount); } }

        /// <summary>
        /// Օգտագործված կանխավճարի վերադարձվող գումար (խմբագրվող)
        /// </summary>
        public string PrePaymentAmount { get => _prePaymentAmount; set { _prePaymentAmount = value; RaisePropertyChanged(() => PrePaymentAmount); } }
        public bool IsActive { get => !string.IsNullOrEmpty(Crn) && !string.IsNullOrEmpty(ReceiptId); }
        public bool HasTicketData { get => TicketData != null; }

        public ReturnReceiptResponseModel TicketData { get; set; }

        /// <summary>
        /// Վերջին վերադարձի տպման արդյունքը, null՝ եթե վերադարձ չի կատարվել
        /// </summary>
        public EcrResponse Result { get; private set; }
        public ObservableCollection<TicketProductData> TicketProductDatas { get; private set; }

        #endregion External properties

        public ReturnTicketViewModel(IEcrSettings ecrSettings, string crn, string ticketNumber = null)
        {
            EcrSettings = ecrSettings;
            Crn = crn;

            TicketProductDatas = new ObservableCollection<TicketProductData>();
            TicketProductDatas.CollectionChanged += OnTicketProductDatasChanged;
            GetTicketDataCommand = new RelayCommand(OnGetTicketData, o => IsActive);
            // CanExecute-ում թվեր չենք կարդում. սխալ մուտքագրումը չպետք է exception նետի (WPF-ը կփլուզվի)
            ReturnTicketDataCommand = new RelayCommand(OnReturnTicket, o => IsActive && TicketData != null && (!_isReturnPartly || TicketProductDatas.Any(s => s.IsReturn)));
        }

        private void OnTicketProductDatasChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Ընտրության կամ քանակի փոփոխության դեպքում գումարները վերահաշվարկվում են
            if (e.NewItems != null)
            {
                foreach (var item in e.NewItems.OfType<TicketProductData>())
                    item.PropertyChanged += (s, args) => RecalculateAmounts();
            }
            RecalculateAmounts();
        }

        /// <summary>
        /// Հաշվարկում է ընտրված ապրանքների արժեքը և բաշխում ReturnReceiptManager.SplitCardFirst-ով
        /// (նախ քարտին, հետո կանխիկին, հետո կանխավճարին)։ Օգտվողը կարող է հետո փոխել գումարները։
        /// </summary>
        private void RecalculateAmounts()
        {
            if (TicketData == null || TicketProductDatas == null)
            {
                ReturnTotal = 0;
                CashAmount = CardAmount = PrePaymentAmount = null;
                return;
            }

            var total = Math.Round(TicketProductDatas.Where(s => s.IsReturn).Sum(s => s.ReturnAmount ?? 0), 2);
            var amounts = ReturnReceiptManager.SplitCardFirst(total, TicketData);

            ReturnTotal = amounts.Total;
            CardAmount = ReturnReceiptManager.FormatNumber(amounts.Card);
            CashAmount = ReturnReceiptManager.FormatNumber(amounts.Cash);
            PrePaymentAmount = ReturnReceiptManager.FormatNumber(amounts.PrePayment);
        }

        private void OnError(string message)
        {
            _errorReported = true;
            MessageManager.ShowMessage(message, "Return ticket");
        }
        private void OnException(Exception ex)
        {
            OnError(ex.Message);
        }
        private void OnReturnTicket(object obj)
        {
            if (TicketData == null) return;

            ReturnItem[] items = null;
            EcrPaid paid = null;
            if (_isReturnPartly)
            {
                string validationError;
                if (!TryBuildReturnItems(out items, out validationError)
                    || !TryBuildPaid(out paid, out validationError)
                    || !ReturnReceiptManager.ValidateReturn(TicketData, items, paid, out validationError))
                {
                    // Պատուհանը մնում է բաց, որ օգտվողը ուղղի մուտքագրածը
                    MessageManager.ShowMessage(validationError, "Ետ վերադարձ", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            // returnTicketId-ն այն կտրոնի համարն է, որով կտրոնը բեռնվել է (ձեռնարկ 4.5.7՝ «Վերադարձվող կտրոնի համար»)։
            // Եթե այն թիվ չէ, օգտագործվում է նախկին արժեքը՝ rseq
            int returnTicketId;
            if (!int.TryParse(_loadedReceiptId, NumberStyles.Integer, CultureInfo.InvariantCulture, out returnTicketId))
            {
                returnTicketId = (int)TicketData.rseq;
            }

            _errorReported = false;
            try
            {
                adapter = new EcrReturnTicketAdapter(EcrSettings, OnError, OnException);

                if (_isReturnPartly)
                {
                    // Կտրոնն արդեն բեռնված և ստուգված է՝ փոխանցում ենք, որ 4.5.6-ը կրկին չուղարկվի
                    adapter.PrintReceiptReturnTicket(returnTicketId, items, paid, _loadedCrn, TicketData);
                }
                else
                {
                    adapter.PrintReceiptReturnTicket(returnTicketId, null, null, _loadedCrn);
                }

                Result = adapter.Result;
                // Սխալն արդեն ցուցադրվել է callback-ով՝ կրկին չենք ցուցադրում
                if (!_errorReported)
                {
                    var isOk = Result != null && Result.Code == EcrResponse.ResponseCodes.Ok;
                    MessageManager.ShowMessage(Result != null ? Result.Description : string.Empty, "ՀԴՄ կտրոնի վերադարձ", MessageBoxButton.OK, isOk ? MessageBoxImage.Information : MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageManager.ShowMessage(ex.Message, "ՀԴՄ կտրոնի վերադարձի սխալ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (adapter != null) adapter.Dispose();
            }

            var handler = CloseRequested;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        #region Internal methods

        /// <summary>
        /// Կարդում է թիվը առանց exception-ի (ReturnReceiptManager.ParseNumber)
        /// </summary>
        internal static double? ParseNumber(string value)
        {
            return ReturnReceiptManager.ParseNumber(value);
        }

        /// <summary>
        /// Կազմում է ընտրված ապրանքների ցանկը մուտքագրածից (տողի համար, քանակ)։
        /// Քանակի սահմանները և գումարները ստուգում է ReturnReceiptManager.ValidateReturn-ը։
        /// </summary>
        private bool TryBuildReturnItems(out ReturnItem[] items, out string error)
        {
            items = null;
            error = null;
            var selected = TicketProductDatas.Where(s => s.IsReturn).ToList();
            if (!selected.Any())
            {
                error = "Որևէ ապրանք ընտրված չէ:";
                return false;
            }

            var result = new List<ReturnItem>();
            foreach (var item in selected)
            {
                int rpid;
                if (!int.TryParse(item.rpid, out rpid))
                {
                    error = string.Format("«{0}» ապրանքի տողի համարը ({1}) անվավեր է:", item.gn, item.rpid);
                    return false;
                }
                var returnQuantity = item.ReturnQuantity;
                if (returnQuantity == null)
                {
                    error = string.Format("«{0}» ապրանքի վերադարձվող քանակը ({1}) թիվ չէ:", item.gn, item.ReturnQty);
                    return false;
                }
                result.Add(new ReturnItem(rpid, returnQuantity.Value));
            }
            items = result.ToArray();
            return true;
        }

        /// <summary>
        /// Կարդում է վերադարձվող գումարները մուտքագրածից (դատարկ՝ 0)։
        /// Հանրագումարի համապատասխանությունը ստուգում է ReturnReceiptManager.ValidateReturn-ը։
        /// </summary>
        private bool TryBuildPaid(out EcrPaid paid, out string error)
        {
            paid = null;
            error = null;
            double cash, card, prePayment;
            if (!TryReadAmount(CashAmount, "Առձեռն", out cash, out error)
                || !TryReadAmount(CardAmount, "Անկանխիկ", out card, out error)
                || !TryReadAmount(PrePaymentAmount, "Կանխավճարի", out prePayment, out error))
            {
                return false;
            }
            paid = new EcrPaid { PaidAmount = cash, PaidAmountCard = card, PrePaymentAmount = prePayment };
            return true;
        }

        private static bool TryReadAmount(string value, string name, out double amount, out string error)
        {
            error = null;
            amount = 0;
            if (string.IsNullOrWhiteSpace(value)) return true;
            var parsed = ParseNumber(value);
            if (parsed == null || parsed.Value < 0)
            {
                error = string.Format("{0} վերադարձվող գումարը ({1}) անվավեր է:", name, value);
                return false;
            }
            amount = parsed.Value;
            return true;
        }

        private void OnGetTicketData(object obj)
        {
            TicketProductDatas.Clear();
            string result = string.Empty;
            _errorReported = false;
            _loadedReceiptId = null;
            _loadedCrn = null;

            try
            {
                adapter = new EcrReturnTicketAdapter(EcrSettings, OnError, OnException);
                var receiptId = ReceiptId != null ? ReceiptId.Trim() : null;
                var crn = Crn != null ? Crn.Trim() : null;
                TicketData = adapter.GetReceiptReturnTicket(receiptId, crn);
                if (TicketData != null)
                {
                    _loadedReceiptId = receiptId;
                    _loadedCrn = crn;
                }
            }
            catch (Exception ex)
            {
                MessageManager.ShowMessage(ex.Message, "ՀԴՄ կտրոնի վերադարձ");
            }
            finally
            {
                if (null != adapter)
                {
                    result = adapter.Result.Description;
                    adapter.Dispose();
                }
            }

            //Fake data for test
            //TicketData = new ReturnReceiptResponseModel
            //{
            //    totals = new TotalModel[] { new TotalModel { gc = "aa" }, new TotalModel { gc = "cc", p = "112", qty = "22" } }
            //};

            if (TicketData != null)
            {
                var ticketDatas = TicketData.totals != null ?
                    TicketData.totals.Select(s => new TicketProductData
                    {
                        rpid = s.rpid,
                        gc = s.gc,
                        adg = s.adg,
                        gn = s.gn,
                        mu = s.mu,
                        qty = s.qty,
                        ReturnQty = s.qty,
                        p = s.p,
                        did = s.did,
                        dt = s.dt,
                        Dtm = s.Dtm,
                        t = s.t,
                        tt = s.tt,
                        dsc = s.dsc,
                        adsc = s.adsc,
                        dsct = s.dsct
                    }).ToList() :
                new List<TicketProductData>();
                foreach (var ticketData in ticketDatas)
                    TicketProductDatas.Add(ticketData);
            }
            else if (!_errorReported)
            {
                // Սխալն արդեն ցուցադրվել է callback-ով՝ կրկին չենք ցուցադրում
                MessageManager.ShowMessage(result, "Վերադարձի կտրոնի ստացում", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            RaisePropertyChanged(() => TicketData);
            RaisePropertyChanged(() => HasTicketData);
        }
        #endregion Internal methods

        #region External methods
        #endregion External methods

        #region Commands
        public ICommand CloseCommand { get; private set; }
        public ICommand GetTicketDataCommand { get; private set; }
        public ICommand ReturnTicketDataCommand { get; private set; }
        #endregion Commands
    }

    public class TicketProductData : TotalModel, INotifyPropertyChanged
    {
        private bool _isReturn;
        private string _returnQty;

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(propertyName));
        }

        public bool IsReturn
        {
            get { return _isReturn; }
            set { _isReturn = value; OnPropertyChanged("IsReturn"); }
        }

        /// <summary>
        /// Վերադարձվող քանակ (խմբագրվող)։ Բնօրինակ qty-ն չի փոխվում։
        /// </summary>
        public string ReturnQty
        {
            get { return _returnQty; }
            set { _returnQty = value; OnPropertyChanged("ReturnQty"); }
        }

        /// <summary>
        /// Վերադարձվող արժեքը՝ tt / qty × վերադարձվող քանակ (tt-ն ներառում է զեղչը)։
        /// tt-ի բացակայության դեպքում՝ p × վերադարձվող քանակ։ null՝ եթե հնարավոր չէ հաշվել։
        /// </summary>
        public double? ReturnAmount
        {
            get { return ReturnReceiptManager.GetReturnAmount(this, ReturnQuantity); }
        }

        /// <summary>
        /// Կտրոնի քանակը, null՝ եթե անվավեր է
        /// </summary>
        public double? OriginalQuantity { get { return ReturnTicketViewModel.ParseNumber(qty); } }

        /// <summary>
        /// Վերադարձվող քանակը, null՝ եթե անվավեր է
        /// </summary>
        public double? ReturnQuantity { get { return ReturnTicketViewModel.ParseNumber(ReturnQty); } }
    }
}
