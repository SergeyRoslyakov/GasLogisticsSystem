using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class RequestDialog : UserControl
    {
        public Request Request { get; private set; }
        public ObservableCollection<Counterparty> Counterparties { get; set; }
        public Counterparty SelectedCounterparty { get; set; }
        public ObservableCollection<string> Statuses { get; set; }

        // Событие для закрытия диалога
        public event EventHandler<RequestDialogResult> DialogClosed;

        public RequestDialog(ObservableCollection<Counterparty> counterparties, Request existingRequest = null)
        {
            InitializeComponent();

            Counterparties = counterparties;
            Statuses = new ObservableCollection<string>
            {
                "New", "Confirmed", "UnderReview", "InRoute", "Completed", "Cancelled"
            };

            if (existingRequest != null)
            {
                Request = existingRequest;
                SelectedCounterparty = Counterparties.FirstOrDefault(c => c.Id == Request.CounterpartyId);
            }
            else
            {
                Request = new Request
                {
                    RequestDate = DateTime.Now,
                    DesiredDeliveryDate = DateTime.Now.AddDays(1),
                    Status = "New"
                };
            }

            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedCounterparty != null)
            {
                Request.CounterpartyId = SelectedCounterparty.Id;
            }

            if (Request.RequestedVolume <= 0)
            {
                MessageBox.Show("Объем должен быть больше 0", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(Request.DeliveryAddress))
            {
                MessageBox.Show("Адрес доставки обязателен", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DialogClosed?.Invoke(this, new RequestDialogResult { Success = true, Request = Request });
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogClosed?.Invoke(this, new RequestDialogResult { Success = false });
        }
    }

    public class RequestDialogResult : EventArgs
    {
        public bool Success { get; set; }
        public Request Request { get; set; }
    }
}