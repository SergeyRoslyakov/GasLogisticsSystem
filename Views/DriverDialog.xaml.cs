using System;
using System.Collections.ObjectModel;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class DriverDialog : Window
    {
        public Driver Driver { get; private set; }
        public ObservableCollection<string> Categories { get; set; }
        public string SelectedCategory { get; set; }

        public DriverDialog(Driver existingDriver = null)
        {
            InitializeComponent();

            Categories = new ObservableCollection<string>
            {
                "B", "C", "D", "E", "B,C", "C,E", "B,C,E"
            };

            if (existingDriver != null)
            {
                Driver = existingDriver;
                SelectedCategory = Driver.LicenseCategory;
            }
            else
            {
                Driver = new Driver
                {
                    LicenseCategory = "B",
                    IsAvailable = true
                };
                SelectedCategory = "B";
            }

            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Driver.FullName))
            {
                MessageBox.Show("ФИО обязательно", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(SelectedCategory))
            {
                MessageBox.Show("Категория прав обязательна", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Driver.LicenseCategory = SelectedCategory;
            DialogResult = true;
            Close();
        }

        // ДОБАВЬТЕ ЭТОТ МЕТОД
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}