using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class RouteDialog : Window
    {
        public Route Route { get; private set; }
        public ObservableCollection<Vehicle> Vehicles { get; set; }
        public ObservableCollection<Driver> Drivers { get; set; }
        public ObservableCollection<Request> SelectedRequests { get; set; }
        public Vehicle SelectedVehicle { get; set; }
        public Driver SelectedDriver { get; set; }

        public RouteDialog(ObservableCollection<Vehicle> vehicles,
                          ObservableCollection<Driver> drivers,
                          ObservableCollection<Request> availableRequests,
                          Route existingRoute = null)
        {
            InitializeComponent();

            Vehicles = vehicles;
            Drivers = drivers;
            SelectedRequests = new ObservableCollection<Request>();

            if (existingRoute != null)
            {
                Route = existingRoute;
                SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == Route.VehicleId);
                SelectedDriver = Drivers.FirstOrDefault(d => d.Id == Route.DriverId);

                // Загружаем заявки для маршрута (если есть)
                // SelectedRequests = ...
            }
            else
            {
                Route = new Route
                {
                    Date = DateTime.Today,
                    Name = $"Маршрут от {DateTime.Today:dd.MM.yyyy}",
                    Status = "Formed",
                    RequestIds = new System.Collections.Generic.List<int>()
                };
            }

            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Route.Name))
            {
                MessageBox.Show("Введите название маршрута", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SelectedVehicle != null)
                Route.VehicleId = SelectedVehicle.Id;

            if (SelectedDriver != null)
                Route.DriverId = SelectedDriver.Id;

            // Сохраняем ID выбранных заявок
            Route.RequestIds = SelectedRequests.Select(r => r.Id).ToList();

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