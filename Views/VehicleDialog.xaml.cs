using System;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class VehicleDialog : Window
    {
        public Vehicle Vehicle { get; private set; }

        public VehicleDialog(Vehicle existingVehicle = null)
        {
            InitializeComponent();

            if (existingVehicle != null)
            {
                Vehicle = existingVehicle;
            }
            else
            {
                Vehicle = new Vehicle
                {
                    IsAvailable = true
                };
            }

            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(Vehicle.LicensePlate))
            {
                MessageBox.Show("Госномер обязателен", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(Vehicle.Make))
            {
                MessageBox.Show("Марка обязательна", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(Vehicle.Model))
            {
                MessageBox.Show("Модель обязательна", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Vehicle.CapacityTons <= 0)
            {
                MessageBox.Show("Грузоподъемность должна быть больше 0", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Vehicle.CapacityM3 <= 0)
            {
                MessageBox.Show("Вместимость должна быть больше 0", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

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