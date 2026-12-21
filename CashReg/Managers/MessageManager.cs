using System.Windows;

namespace CashReg.Managers
{
    /// <summary>
    /// Հաղորդագրությունների ցուցադրում (WPF MessageBox)
    /// </summary>
    public class MessageManager
    {
        /// <summary>
        /// Ցույց է տալիս MessageBox
        /// </summary>
        /// <param name="message">Տեքստը</param>
        /// <param name="title">Վերնագիրը</param>
        /// <param name="messageBoxButton">Կոճակները (լռելյայն՝ OK)</param>
        /// <param name="messageBoxImage">Պատկերը (լռելյայն՝ Error)</param>
        public static void ShowMessage(string message, string title, MessageBoxButton messageBoxButton = MessageBoxButton.OK, MessageBoxImage messageBoxImage = MessageBoxImage.Error)
        {
            MessageBox.Show(message, title, messageBoxButton, messageBoxImage);
        }
    }
}
