using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class RequestDialogWindow : Window
    {
        public Request Request { get; private set; }
        public ObservableCollection<Counterparty> Counterparties { get; set; }
        public Counterparty SelectedCounterparty { get; set; }
        public ObservableCollection<string> Statuses { get; set; }

        public RequestDialogWindow(ObservableCollection<Counterparty> counterparties, Request existingRequest = null)
        {
            InitializeComponent();

            // Убедитесь, что коллекция присваивается и не null
            Counterparties = counterparties ?? new ObservableCollection<Counterparty>();

            // Добавьте отладку
            System.Diagnostics.Debug.WriteLine($"RequestDialogWindow: получено {Counterparties.Count} контрагентов");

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

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("=== RequestDialogWindow загружен ===");
            System.Diagnostics.Debug.WriteLine($"Counterparties.Count: {Counterparties?.Count ?? 0}");

            if (Counterparties != null && Counterparties.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine($"Первый контрагент: {Counterparties[0].Name}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("⚠️ Коллекция Counterparties пуста или null!");
            }
        }
        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверка обязательных полей
            if (SelectedCounterparty == null)
            {
                MessageBox.Show("Выберите контрагента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Request.RequestedVolume <= 0)
            {
                MessageBox.Show("Объем должен быть больше 0", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(Request.DeliveryAddress))
            {
                MessageBox.Show("Адрес доставки обязателен", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Request.CounterpartyId = SelectedCounterparty.Id;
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