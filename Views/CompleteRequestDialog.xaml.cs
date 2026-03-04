using System;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class CompleteRequestDialog : Window
    {
        public Request Request { get; private set; }
        public decimal ActualVolume { get; set; }

        public CompleteRequestDialog(Request request)
        {
            InitializeComponent();
            Request = request;
            ActualVolume = request.RequestedVolume; // По умолчанию запланированный объем
            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (ActualVolume <= 0)
            {
                MessageBox.Show("Введите фактический объем поставки (больше 0)",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Обновляем данные заявки
            Request.ActualVolume = ActualVolume;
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