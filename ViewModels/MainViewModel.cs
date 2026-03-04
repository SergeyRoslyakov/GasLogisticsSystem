using GasLogisticsSystem.Models;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace GasLogisticsSystem.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly AuthService _authService;
        private readonly User _currentUser;
        private string _statusMessage;
        private bool _isLoading;
        private object _currentView;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // Коллекции данных
        public ObservableCollection<Request> Requests { get; set; } = new ObservableCollection<Request>();
        public ObservableCollection<Counterparty> Counterparties { get; set; } = new ObservableCollection<Counterparty>();
        public ObservableCollection<Vehicle> Vehicles { get; set; } = new ObservableCollection<Vehicle>();
        public ObservableCollection<Driver> Drivers { get; set; } = new ObservableCollection<Driver>();
        public ObservableCollection<Route> Routes { get; set; } = new ObservableCollection<Route>();

        public MainViewModel(DatabaseService databaseService, AuthService authService, User currentUser)
        {
            _databaseService = databaseService;
            _authService = authService;
            _currentUser = currentUser;

            // Инициализация команд с проверкой прав
            ShowDashboardCommand = new RelayCommand(_ => ShowDashboard(), _ => true);
            ShowRequestsCommand = new RelayCommand(_ => ShowRequests(), _ => _currentUser.CanViewRequests);
            ShowRoutesCommand = new RelayCommand(_ => ShowRoutes(), _ => _currentUser.CanViewRoutes);
            ShowCounterpartiesCommand = new RelayCommand(_ => ShowCounterparties(), _ => _currentUser.CanViewCounterparties);
            ShowVehiclesCommand = new RelayCommand(_ => ShowVehicles(), _ => _currentUser.CanViewVehicles);
            ShowDriversCommand = new RelayCommand(_ => ShowDrivers(), _ => _currentUser.CanViewDrivers);
            ShowSettingsCommand = new RelayCommand(_ => ShowSettings(), _ => _currentUser.CanViewSettings);
            LogoutCommand = new RelayCommand(_ => Logout(), _ => true);

            // Загружаем все данные сразу при старте
            _ = LoadAllDataAsync();
        }

        public User CurrentUser => _currentUser;

        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(nameof(StatusMessage)); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(nameof(IsLoading)); }
        }

        public object CurrentView
        {
            get => _currentView;
            set { _currentView = value; OnPropertyChanged(nameof(CurrentView)); }
        }

        // Команды
        public ICommand ShowDashboardCommand { get; }
        public ICommand ShowRequestsCommand { get; }
        public ICommand ShowRoutesCommand { get; }
        public ICommand ShowCounterpartiesCommand { get; }
        public ICommand ShowVehiclesCommand { get; }
        public ICommand ShowDriversCommand { get; }
        public ICommand ShowSettingsCommand { get; }
        public ICommand LogoutCommand { get; }

        // Загрузка всех данных
        private async Task LoadAllDataAsync()
        {
            IsLoading = true;
            StatusMessage = "Загрузка данных...";

            try
            {
                await _databaseService.OpenConnectionAsync();

                // ЗАГРУЖАЕМ ВСЕ ДАННЫЕ, НЕЗАВИСИМО ОТ ПРАВ
                // Потом при отображении будут фильтроваться по правам
                await Task.WhenAll(
                    LoadRequestsAsync(),
                    LoadCounterpartiesAsync(),
                    LoadVehiclesAsync(),
                    LoadDriversAsync(),
                    LoadRoutesAsync()
                );

                StatusMessage = $"Готово. Пользователь: {_currentUser.FullName} ({_currentUser.RoleDisplay})";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка загрузки: {ex.Message}";
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _databaseService.CloseConnection();
                IsLoading = false;
            }
        }

        private async Task LoadRequestsAsync()
        {
            try
            {
                var requests = await _databaseService.GetAllRequestsAsync();
                Requests.Clear();

                foreach (var request in requests.OrderByDescending(r => r.RequestDate))
                {
                    Requests.Add(request);
                }

                Console.WriteLine($"✅ Загружено заявок: {Requests.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки заявок: {ex.Message}");
            }
        }

        private async Task LoadCounterpartiesAsync()
        {
            try
            {
                var counterparties = await _databaseService.GetAllCounterpartiesAsync();
                Counterparties.Clear();
                foreach (var counterparty in counterparties.OrderBy(c => c.Name))
                {
                    Counterparties.Add(counterparty);
                }

                System.Diagnostics.Debug.WriteLine($"✅ Загружено контрагентов: {Counterparties.Count}");

                // Если контрагентов нет, добавьте тестовые данные
                if (Counterparties.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("⚠️ Контрагенты не найдены в БД!");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Ошибка загрузки контрагентов: {ex.Message}");
            }
        }

        private async Task LoadVehiclesAsync()
        {
            try
            {
                var vehicles = await _databaseService.GetAllVehiclesAsync();
                Vehicles.Clear();

                foreach (var vehicle in vehicles.OrderBy(v => v.LicensePlate))
                {
                    Vehicles.Add(vehicle);
                }

                Console.WriteLine($"✅ Загружено транспорта: {Vehicles.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки транспорта: {ex.Message}");
            }
        }

        private async Task LoadDriversAsync()
        {
            try
            {
                var drivers = await _databaseService.GetAllDriversAsync();
                Drivers.Clear();

                foreach (var driver in drivers.OrderBy(d => d.FullName))
                {
                    Drivers.Add(driver);
                }

                Console.WriteLine($"✅ Загружено водителей: {Drivers.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки водителей: {ex.Message}");
            }
        }

        private async Task LoadRoutesAsync()
        {
            try
            {
                var routes = await _databaseService.GetAllRoutesAsync();
                Routes.Clear();

                foreach (var route in routes.OrderByDescending(r => r.Date))
                {
                    // Загружаем связанные данные
                    if (route.VehicleId.HasValue)
                    {
                        route.Vehicle = Vehicles.FirstOrDefault(v => v.Id == route.VehicleId.Value);
                    }

                    if (route.DriverId.HasValue)
                    {
                        route.Driver = Drivers.FirstOrDefault(d => d.Id == route.DriverId.Value);
                    }

                    Routes.Add(route);
                }

                Console.WriteLine($"✅ Загружено маршрутов: {Routes.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки маршрутов: {ex.Message}");
            }
        }

        private void ShowDashboard()
        {
            var viewModel = new DashboardViewModel(this);
            CurrentView = new DashboardView { DataContext = viewModel };
            StatusMessage = "Панель управления";
        }

        private void ShowRequests()
        {
            var viewModel = new RequestsViewModel(_databaseService, Requests, Counterparties, _currentUser);
            CurrentView = new RequestsView { DataContext = viewModel };
            StatusMessage = $"Просмотр заявок (всего: {Requests.Count})";
        }

        private void ShowRoutes()
        {
            var viewModel = new RoutesViewModel(_databaseService, Routes, _currentUser);
            CurrentView = new RoutesView { DataContext = viewModel };
            StatusMessage = $"Просмотр маршрутов (всего: {Routes.Count})";
        }

        private void ShowCounterparties()
        {
            var viewModel = new CounterpartiesViewModel(_databaseService, Counterparties, _currentUser);
            CurrentView = new CounterpartiesView { DataContext = viewModel };
            StatusMessage = $"Просмотр контрагентов (всего: {Counterparties.Count})";
        }

        private void ShowVehicles()
        {
            var viewModel = new VehiclesViewModel(_databaseService, Vehicles, _currentUser);
            CurrentView = new VehiclesView { DataContext = viewModel };
            StatusMessage = $"Просмотр транспорта (всего: {Vehicles.Count})";
        }

        private void ShowDrivers()
        {
            var viewModel = new DriversViewModel(_databaseService, Drivers, _currentUser);
            CurrentView = new DriversView { DataContext = viewModel };
            StatusMessage = $"Просмотр водителей (всего: {Drivers.Count})";
        }

        private void ShowSettings()
        {
            var viewModel = new SettingsViewModel(_databaseService, _currentUser);
            CurrentView = new SettingsView { DataContext = viewModel };
            StatusMessage = "Настройки системы";
        }

        private void Logout()
        {
            _authService.Logout();
            var loginWindow = new LoginWindow(_authService);
            loginWindow.Show();
            Application.Current.MainWindow.Close();
        }
    }
}