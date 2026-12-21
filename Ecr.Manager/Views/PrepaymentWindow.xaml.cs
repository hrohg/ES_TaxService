using Ecr.Manager.ViewModels;
using System.Windows;

namespace Ecr.Manager.Views
{
    /// <summary>
    /// Interaction logic for PrepaymentWindow.xaml
    /// </summary>
    public partial class PrepaymentWindow : Window
    {
        public PrepaymentWindow(PrepaymentViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            // «Տպել»-ը պատուհանը փակում է միայն հաջող տպումից հետո.
            // ստուգման կամ ՀԴՄ-ի սխալի դեպքում պատուհանը մնում է բաց, որ օգտվողը ուղղի մուտքագրածը
            if (viewModel != null) viewModel.CloseRequested += (s, e) => Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
