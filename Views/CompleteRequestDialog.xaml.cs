using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class CompleteRequestDialog : Window
    {
        public Request Request { get; private set; }

        public CompleteRequestDialog(Request request)
        {
            InitializeComponent();
            Request = request;
            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (Request.ActualVolume <= 0)
            {
                MessageBox.Show("Введите фактический объем", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Request.Status = "Completed";
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}