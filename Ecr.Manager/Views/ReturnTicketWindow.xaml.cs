using Ecr.Manager.ViewModels;
using System.Windows;

namespace Ecr.Manager.Views
{
    /// <summary>
    /// Interaction logic for ReturnTicketWindow.xaml
    /// </summary>

    public partial class ReturnTicketWindow : Window
    {        
        public ReturnTicketWindow(ReturnTicketViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            // «Հաստատել»-ը պատուհանը փակում է միայն հարցումն ուղարկելուց հետո.
            // ստուգման սխալի դեպքում պատուհանը մնում է բաց
            if (viewModel != null) viewModel.CloseRequested += (s, e) => Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
