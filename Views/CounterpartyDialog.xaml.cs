using System;
using System.Collections.ObjectModel;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class CounterpartyDialog : Window
    {
        public Counterparty Counterparty { get; private set; }
        public ObservableCollection<string> Types { get; set; }
        public string SelectedType { get; set; }

        public CounterpartyDialog(Counterparty existingCounterparty = null)
        {
            InitializeComponent();

            Types = new ObservableCollection<string>
            {
                "LegalEntity", "Individual", "BudgetOrganization"
            };

            if (existingCounterparty != null)
            {
                Counterparty = existingCounterparty;
                SelectedType = Counterparty.Type;
            }
            else
            {
                Counterparty = new Counterparty
                {
                    Type = "LegalEntity"
                };
                SelectedType = "LegalEntity";
            }

            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Counterparty.Name))
            {
                MessageBox.Show("Наименование обязательно", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(Counterparty.Inn))
            {
                MessageBox.Show("ИНН обязателен", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(SelectedType))
            {
                MessageBox.Show("Тип контрагента обязателен", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Counterparty.Type = SelectedType;
            DialogResult = true;
            Close();
        }

        // ДОБАВЬТЕ ЭТОТ МЕТОД ЕСЛИ ЕГО НЕТ
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}