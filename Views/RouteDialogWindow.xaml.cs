using GasLogisticsSystem.Models;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GasLogisticsSystem.Views
{
    public partial class RouteDialogWindow : Window
    {
        public Route Route { get; private set; }
        public ObservableCollection<Vehicle> Vehicles { get; set; }
        public ObservableCollection<Driver> Drivers { get; set; }
        public ObservableCollection<Request> AvailableRequests { get; set; }
        public ObservableCollection<RequestItem> SelectedRequests { get; set; }
        public ObservableCollection<string> Statuses { get; set; }

        public Vehicle SelectedVehicle { get; set; }
        public Driver SelectedDriver { get; set; }
        public string SelectedStatus { get; set; }

        public bool IsNewRoute { get; private set; }

        private string _searchText;
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(FilteredAvailableRequests));
            }
        }

        // Команды
        public ICommand OptimizeRouteCommand { get; }
        public ICommand AddRequestCommand { get; }
        public ICommand RemoveRequestCommand { get; }
        public ICommand AddAllRequestsCommand { get; }
        public ICommand RemoveAllRequestsCommand { get; }
        public ICommand MoveUpCommand { get; }
        public ICommand MoveDownCommand { get; }

        public ObservableCollection<RequestItem> FilteredAvailableRequests
        {
            get
            {
                if (string.IsNullOrWhiteSpace(SearchText))
                    return new ObservableCollection<RequestItem>(
                        AvailableRequests.Select(r => new RequestItem(r)));

                var search = SearchText.ToLower();
                return new ObservableCollection<RequestItem>(
                    AvailableRequests.Where(r =>
                        r.DeliveryAddress.ToLower().Contains(search))
                        .Select(r => new RequestItem(r)));
            }
        }

        public RouteDialogWindow(ObservableCollection<Vehicle> vehicles,
                         ObservableCollection<Driver> drivers,
                         ObservableCollection<Request> availableRequests,
                         Route existingRoute = null)
        {
            InitializeComponent();

            Vehicles = vehicles;
            Drivers = drivers;
            AvailableRequests = availableRequests;
            SelectedRequests = new ObservableCollection<RequestItem>();

            Statuses = new ObservableCollection<string>
            {
                "Formed", "InProgress", "Completed", "Cancelled"
            };

            // Инициализация команд
            OptimizeRouteCommand = new RelayCommand(_ => OptimizeRoute(), _ => SelectedRequests.Count > 1);
            AddRequestCommand = new RelayCommand(parameter => AddRequest(parameter as RequestItem));
            RemoveRequestCommand = new RelayCommand(parameter => RemoveRequest(parameter as RequestItem));
            AddAllRequestsCommand = new RelayCommand(_ => AddAllRequests());
            RemoveAllRequestsCommand = new RelayCommand(_ => RemoveAllRequests());
            MoveUpCommand = new RelayCommand(parameter => MoveUp(parameter as RequestItem));
            MoveDownCommand = new RelayCommand(parameter => MoveDown(parameter as RequestItem));

            if (existingRoute != null)
            {
                Route = existingRoute;
                SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == Route.VehicleId);
                SelectedDriver = Drivers.FirstOrDefault(d => d.Id == Route.DriverId);
                SelectedStatus = Route.Status;
                IsNewRoute = false;

                // Загружаем заявки для маршрута
                if (Route.RequestIds != null && Route.RequestIds.Any())
                {
                    var requests = AvailableRequests.Where(r => Route.RequestIds.Contains(r.Id))
                                                    .Select(r => new RequestItem(r));
                    foreach (var item in requests)
                    {
                        SelectedRequests.Add(item);
                    }
                    UpdateOrderNumbers();
                }
            }
            else
            {
                Route = new Route
                {
                    Date = DateTime.Today,
                    Name = $"Маршрут от {DateTime.Today:dd.MM.yyyy}",
                    Status = "Formed",
                    DistanceKm = 0,
                    RequestIds = new List<int>()
                };
                SelectedStatus = "Formed";
                IsNewRoute = true;
            }

            DataContext = this;
        }

        // Класс для отображения заявок с порядковым номером
        public class RequestItem
        {
            public Request Source { get; set; }
            public int Id => Source.Id;
            public string DeliveryAddress => Source.DeliveryAddress;
            public decimal RequestedVolume => Source.RequestedVolume;
            public int Order { get; set; }

            public string DisplayText => $"{Order}. {DeliveryAddress} (Объем: {RequestedVolume} м³)";

            public RequestItem(Request source, int order = 0)
            {
                Source = source;
                Order = order;
            }
        }
        // Добавьте этот метод в RouteDialogWindow.xaml.cs
        private void AvailableRequest_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is ListBoxItem item && item.DataContext is RequestItem requestItem)
            {
                AddRequest(requestItem);
            }
        }

        private void UpdateOrderNumbers()
        {
            for (int i = 0; i < SelectedRequests.Count; i++)
            {
                SelectedRequests[i].Order = i + 1;
            }
            OnPropertyChanged(nameof(SelectedRequests));
        }

        // Оптимизация маршрута
        private void OptimizeRoute()
        {
            if (SelectedRequests.Count < 2) return;

            // Создаем список точек для оптимизации
            var points = SelectedRequests.Select(r => new RoutingService.Point
            {
                Id = r.Id,
                Latitude = r.Source.Latitude,
                Longitude = r.Source.Longitude,
                Volume = (double)r.Source.RequestedVolume,
                IsUrgent = r.Source.IsUrgent,
                Priority = r.Source.IsSociallySignificant ? 2 : (r.Source.IsUrgent ? 1 : 0)
            }).ToList();

            // Используем RoutingService для оптимизации
            var routingService = new RoutingService();
            var optimizedOrder = routingService.OptimizeRoute(points);

            if (optimizedOrder != null && optimizedOrder.Any())
            {
                // Переупорядочиваем SelectedRequests
                var reordered = new ObservableCollection<RequestItem>();
                foreach (var id in optimizedOrder)
                {
                    var item = SelectedRequests.FirstOrDefault(r => r.Id == id);
                    if (item != null)
                    {
                        reordered.Add(item);
                    }
                }

                SelectedRequests.Clear();
                foreach (var item in reordered)
                {
                    SelectedRequests.Add(item);
                }

                UpdateOrderNumbers();

                // Рассчитываем общее расстояние
                double totalDistance = 0;
                for (int i = 0; i < SelectedRequests.Count - 1; i++)
                {
                    var p1 = points.First(p => p.Id == SelectedRequests[i].Id);
                    var p2 = points.First(p => p.Id == SelectedRequests[i + 1].Id);
                    totalDistance += routingService.CalculateDistance(
                        p1.Latitude, p1.Longitude, p2.Latitude, p2.Longitude);
                }

                Route.DistanceKm = (decimal)totalDistance;
                OnPropertyChanged(nameof(Route));

                MessageBox.Show($"Маршрут оптимизирован! Расстояние: {Route.DistanceKm:N1} км",
                    "Оптимизация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void AddRequest(RequestItem item)
        {
            if (item == null) return;

            AvailableRequests.Remove(item.Source);
            var newItem = new RequestItem(item.Source);
            SelectedRequests.Add(newItem);
            UpdateOrderNumbers();

            OnPropertyChanged(nameof(FilteredAvailableRequests));
        }

        private void RemoveRequest(RequestItem item)
        {
            if (item == null) return;

            SelectedRequests.Remove(item);
            AvailableRequests.Add(item.Source);
            UpdateOrderNumbers();

            OnPropertyChanged(nameof(FilteredAvailableRequests));
        }

        private void AddAllRequests()
        {
            foreach (var item in FilteredAvailableRequests.ToList())
            {
                AvailableRequests.Remove(item.Source);
                SelectedRequests.Add(new RequestItem(item.Source));
            }
            UpdateOrderNumbers();
            OnPropertyChanged(nameof(FilteredAvailableRequests));
        }

        private void RemoveAllRequests()
        {
            foreach (var item in SelectedRequests.ToList())
            {
                AvailableRequests.Add(item.Source);
                SelectedRequests.Remove(item);
            }
            OnPropertyChanged(nameof(FilteredAvailableRequests));
        }

        private void MoveUp(RequestItem item)
        {
            if (item == null || SelectedRequests.Count < 2) return;

            var index = SelectedRequests.IndexOf(item);
            if (index > 0)
            {
                SelectedRequests.Move(index, index - 1);
                UpdateOrderNumbers();
            }
        }

        private void MoveDown(RequestItem item)
        {
            if (item == null || SelectedRequests.Count < 2) return;

            var index = SelectedRequests.IndexOf(item);
            if (index < SelectedRequests.Count - 1)
            {
                SelectedRequests.Move(index, index + 1);
                UpdateOrderNumbers();
            }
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

            if (SelectedRequests.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одну заявку в маршрут", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Сохраняем выбранные значения
            if (SelectedVehicle != null)
                Route.VehicleId = SelectedVehicle.Id;

            if (SelectedDriver != null)
                Route.DriverId = SelectedDriver.Id;

            Route.Status = SelectedStatus;

            // Сохраняем ID выбранных заявок в правильном порядке
            Route.RequestIds = SelectedRequests.Select(r => r.Id).ToList();

            // Сохраняем последовательность точек (для будущего использования)
            var sequence = SelectedRequests.Select(r => r.Id).ToList();
            Route.PointsSequence = System.Text.Json.JsonSerializer.Serialize(sequence);

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(propertyName));
        }
    }
}