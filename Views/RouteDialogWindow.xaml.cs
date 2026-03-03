using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class RouteDialogWindow : Window
    {
        public Route Route { get; private set; }
        public ObservableCollection<Vehicle> Vehicles { get; set; }
        public ObservableCollection<Driver> Drivers { get; set; }
        public ObservableCollection<Request> AvailableRequests { get; set; }
        public ObservableCollection<Request> SelectedRequests { get; set; }
        public ObservableCollection<string> Statuses { get; set; }

        public Vehicle SelectedVehicle { get; set; }
        public Driver SelectedDriver { get; set; }
        public string SelectedStatus { get; set; }

        public bool IsNewRoute { get; private set; }

        public RouteDialogWindow(ObservableCollection<Vehicle> vehicles,
                                 ObservableCollection<Driver> drivers,
                                 ObservableCollection<Request> availableRequests,
                                 Route existingRoute = null)
        {
            InitializeComponent();

            Vehicles = vehicles;
            Drivers = drivers;
            AvailableRequests = availableRequests;
            SelectedRequests = new ObservableCollection<Request>();

            Statuses = new ObservableCollection<string>
            {
                "Formed", "InProgress", "Completed", "Cancelled"
            };

            if (existingRoute != null)
            {
                Route = existingRoute;
                SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == Route.VehicleId);
                SelectedDriver = Drivers.FirstOrDefault(d => d.Id == Route.DriverId);
                SelectedStatus = Route.Status;
                IsNewRoute = false;
            }
            else
            {
                Route = new Route
                {
                    Date = DateTime.Today,
                    Name = $"Маршрут от {DateTime.Today:dd.MM.yyyy}",
                    Status = "Formed",
                    DistanceKm = 0,
                    RequestIds = new System.Collections.Generic.List<int>()
                };
                SelectedStatus = "Formed";
                IsNewRoute = true;
            }

            DataContext = this;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(Route.Name))
            {
                MessageBox.Show("Введите название маршрута", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Сохраняем выбранные значения
            if (SelectedVehicle != null)
                Route.VehicleId = SelectedVehicle.Id;

            if (SelectedDriver != null)
                Route.DriverId = SelectedDriver.Id;

            Route.Status = SelectedStatus;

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