using Ecr.Manager.ViewModels;
using System.Windows;

namespace Ecr.Manager.Views
{
    /// <summary>
    /// Interaction logic for PrepaymentReturnWindow.xaml
    /// </summary>
    public partial class PrepaymentReturnWindow : Window
    {
        public PrepaymentReturnWindow(PrepaymentReturnViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            // «Վերադարձնել»-ը պատուհանը փակում է միայն հաջող վերադարձից հետո.
            // ստուգման կամ ՀԴՄ-ի սխալի դեպքում պատուհանը մնում է բաց, որ օգտվողը ուղղի մուտքագրածը
            if (viewModel != null) viewModel.CloseRequested += (s, e) => Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
