using GasLogisticsSystem.Models;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace GasLogisticsSystem.ViewModels
{
    public class RoutesViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;
        private ObservableCollection<Route> _routes;
        private ObservableCollection<Vehicle> _vehicles;
        private ObservableCollection<Driver> _drivers;
        private ObservableCollection<Request> _availableRequests;
        private ObservableCollection<Request> _allRequests; // Все заявки для проверки статусов
        private Route _selectedRoute;
        private Request _selectedRequest;
        private string _searchText;
        private DateTime _startDate = DateTime.Now.AddDays(-7);
        private DateTime _endDate = DateTime.Now.AddDays(7);
        private bool _showOnlyActive = false;
        public User CurrentUser => _currentUser;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public RoutesViewModel(DatabaseService databaseService,
                                ObservableCollection<Route> routes,
                                User currentUser)
        {
            _databaseService = databaseService;
            _routes = routes;
            _currentUser = currentUser;
            _vehicles = new ObservableCollection<Vehicle>();
            _drivers = new ObservableCollection<Driver>();
            _availableRequests = new ObservableCollection<Request>();
            _allRequests = new ObservableCollection<Request>();

            // Основные команды
            CreateRouteCommand = new RelayCommand(async _ => await CreateRouteAsync(),
                _ => _currentUser.CanCreateRoutes);
            EditRouteCommand = new RelayCommand(async _ => await EditRouteAsync(),
                _ => SelectedRoute != null && _currentUser.CanEditRoutes);
            DeleteRouteCommand = new RelayCommand(async _ => await DeleteRouteAsync(),
                _ => SelectedRoute != null && _currentUser.CanDeleteRoutes);
            ViewRouteDetailsCommand = new RelayCommand(_ => ViewRouteDetails(),
                _ => SelectedRoute != null);
            RefreshCommand = new RelayCommand(async _ => await LoadRoutesAsync());
            ApplyFilterCommand = new RelayCommand(_ => ApplyFilter());
            ExportRoutesCommand = new RelayCommand(_ => ExportRoutes(),
                _ => _currentUser.CanViewRoutes);

            // Команды для водителя
            StartRouteCommand = new RelayCommand(async _ => await StartRoute(),
                _ => CanStartRoute);
            CompleteRouteCommand = new RelayCommand(async _ => await CompleteRoute(),
                _ => CanCompleteRoute);
            CompleteRequestCommand = new RelayCommand(async _ => await CompleteRequest(),
                _ => CanCompleteRequest);

            // Загружаем данные
            _ = InitializeAsync();
        }

        // Коллекции
        public ObservableCollection<Route> FilteredRoutes
        {
            get
            {
                var query = _routes.AsEnumerable();

                // Фильтр по дате
                query = query.Where(r => r.Date.Date >= _startDate.Date && r.Date.Date <= _endDate.Date);

                // Фильтр по статусу
                if (ShowOnlyActive)
                {
                    query = query.Where(r => r.Status == "Formed" || r.Status == "InProgress");
                }

                // Поиск по названию
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    string search = SearchText.ToLower();
                    query = query.Where(r => r.Name.ToLower().Contains(search));
                }

                return new ObservableCollection<Route>(query.OrderByDescending(r => r.Date));
            }
        }

        public Route SelectedRoute
        {
            get => _selectedRoute;
            set
            {
                _selectedRoute = value;
                OnPropertyChanged(nameof(SelectedRoute));
                OnPropertyChanged(nameof(CanStartRoute));
                OnPropertyChanged(nameof(CanCompleteRoute));
                OnPropertyChanged(nameof(CanCompleteRequest));

                // При выборе маршрута обновляем список заявок для водителя
                if (value != null && _currentUser.IsDriver)
                {
                    LoadRequestsForSelectedRoute();
                }
            }
        }

        public Request SelectedRequest
        {
            get => _selectedRequest;
            set
            {
                _selectedRequest = value;
                OnPropertyChanged(nameof(SelectedRequest));
                OnPropertyChanged(nameof(CanCompleteRequest));
            }
        }

        public ObservableCollection<Request> RouteRequests { get; set; } = new ObservableCollection<Request>();

        public ObservableCollection<Vehicle> Vehicles
        {
            get => _vehicles;
            set { _vehicles = value; OnPropertyChanged(nameof(Vehicles)); }
        }

        public ObservableCollection<Driver> Drivers
        {
            get => _drivers;
            set { _drivers = value; OnPropertyChanged(nameof(Drivers)); }
        }

        public ObservableCollection<Request> AvailableRequests
        {
            get => _availableRequests;
            set { _availableRequests = value; OnPropertyChanged(nameof(AvailableRequests)); }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(FilteredRoutes));
            }
        }

        public DateTime StartDate
        {
            get => _startDate;
            set
            {
                _startDate = value;
                OnPropertyChanged(nameof(StartDate));
                OnPropertyChanged(nameof(FilteredRoutes));
            }
        }

        public DateTime EndDate
        {
            get => _endDate;
            set
            {
                _endDate = value;
                OnPropertyChanged(nameof(EndDate));
                OnPropertyChanged(nameof(FilteredRoutes));
            }
        }

        public bool ShowOnlyActive
        {
            get => _showOnlyActive;
            set
            {
                _showOnlyActive = value;
                OnPropertyChanged(nameof(ShowOnlyActive));
                OnPropertyChanged(nameof(FilteredRoutes));
            }
        }

        // Статистика
        public int TotalRoutes => _routes.Count;
        public int ActiveRoutes => _routes.Count(r => r.Status == "Formed" || r.Status == "InProgress");
        public int CompletedRoutes => _routes.Count(r => r.Status == "Completed");
        public decimal TotalDistance => _routes.Sum(r => r.DistanceKm);

        // Свойства для проверки доступности команд водителя
        public bool CanStartRoute
        {
            get
            {
                // Только для водителя
                if (!_currentUser.IsDriver)
                {
                    System.Diagnostics.Debug.WriteLine("CanStartRoute: false - пользователь не водитель");
                    return false;
                }

                // Должен быть выбран маршрут
                if (SelectedRoute == null)
                {
                    System.Diagnostics.Debug.WriteLine("CanStartRoute: false - маршрут не выбран");
                    return false;
                }

                // Маршрут должен быть в статусе "Сформирован"
                if (SelectedRoute.Status != "Formed")
                {
                    System.Diagnostics.Debug.WriteLine($"CanStartRoute: false - статус маршрута {SelectedRoute.Status}, ожидается Formed");
                    return false;
                }

                System.Diagnostics.Debug.WriteLine("CanStartRoute: true - можно начинать маршрут");
                return true;
            }
        }

        public bool CanCompleteRoute => _currentUser.IsDriver &&
                                         SelectedRoute != null &&
                                         SelectedRoute.Status == "InProgress" &&
                                         SelectedRoute.IsAllRequestsCompleted();

        public bool CanCompleteRequest => _currentUser.IsDriver &&
                                           SelectedRequest != null &&
                                           SelectedRequest.Status == "InRoute";

        // Команды
        public ICommand CreateRouteCommand { get; }
        public ICommand EditRouteCommand { get; }
        public ICommand DeleteRouteCommand { get; }
        public ICommand ViewRouteDetailsCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ApplyFilterCommand { get; }
        public ICommand ExportRoutesCommand { get; }
        public ICommand StartRouteCommand { get; }
        private ICommand _showRouteRequestsCommand;

        public ICommand CompleteRouteCommand { get; }
        public ICommand CompleteRequestCommand { get; }

        // Инициализация - загрузка всех данных
        private async Task InitializeAsync()
        {
            await LoadVehiclesAndDriversAsync();
            await LoadAvailableRequestsAsync();
            await LoadAllRequestsAsync();
            await LoadRoutesAsync();
        }


        public void LoadRequestsForSelectedRoute()
        {
            if (SelectedRoute == null)
            {
                Debug.WriteLine("LoadRequestsForSelectedRoute: SelectedRoute = null");
                RouteRequests?.Clear();
                return;
            }

            if (_allRequests == null)
            {
                Debug.WriteLine("LoadRequestsForSelectedRoute: _allRequests = null");
                return;
            }

            Debug.WriteLine($"LoadRequestsForSelectedRoute: Маршрут ID={SelectedRoute.Id}, {SelectedRoute.Name}");
            Debug.WriteLine($"RequestIds: {string.Join(", ", SelectedRoute.RequestIds ?? new List<int>())}");

            var requests = _allRequests.Where(r => SelectedRoute.RequestIds.Contains(r.Id)).ToList();
            Debug.WriteLine($"Найдено заявок: {requests.Count}");

            RouteRequests.Clear();

            int order = 1;
            foreach (var request in requests)
            {
                Debug.WriteLine($"  Добавляем заявку {order}: ID={request.Id}, Адрес={request.DeliveryAddress}");
                request.Order = order++;
                RouteRequests.Add(request);
            }

            OnPropertyChanged(nameof(RouteRequests));
            Debug.WriteLine($"RouteRequests.Count после загрузки: {RouteRequests.Count}");
        }

        // Загрузка транспорта и водителей
        private async Task LoadVehiclesAndDriversAsync()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();

                var vehicles = await _databaseService.GetAllVehiclesAsync();
                Application.Current.Dispatcher.Invoke(() =>
                {
                    _vehicles.Clear();
                    foreach (var v in vehicles)
                    {
                        _vehicles.Add(v);
                    }
                });

                var drivers = await _databaseService.GetAllDriversAsync();
                Application.Current.Dispatcher.Invoke(() =>
                {
                    _drivers.Clear();
                    foreach (var d in drivers)
                    {
                        _drivers.Add(d);
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки транспорта/водителей: {ex.Message}");
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        // Загрузка доступных заявок для планирования
        private async Task LoadAvailableRequestsAsync()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var requests = await _databaseService.GetRequestsForPlanningAsync();

                Application.Current.Dispatcher.Invoke(() =>
                {
                    _availableRequests.Clear();
                    foreach (var r in requests)
                    {
                        _availableRequests.Add(r);
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки заявок для планирования: {ex.Message}");
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        // Загрузка всех заявок
        private async Task LoadAllRequestsAsync()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var requests = await _databaseService.GetAllRequestsAsync();

                _allRequests.Clear();
                foreach (var r in requests)
                {
                    _allRequests.Add(r);
                }

                System.Diagnostics.Debug.WriteLine($"LoadAllRequestsAsync: загружено {_allRequests.Count} заявок");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки всех заявок: {ex.Message}");
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        // Загрузка маршрутов
        private async Task LoadRoutesAsync()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var routes = await _databaseService.GetAllRoutesAsync();

                Application.Current.Dispatcher.Invoke(() =>
                {
                    _routes.Clear();
                    foreach (var route in routes)
                    {
                        // Загружаем связанные данные
                        if (route.VehicleId.HasValue)
                        {
                            route.Vehicle = _vehicles.FirstOrDefault(v => v.Id == route.VehicleId.Value);
                        }

                        if (route.DriverId.HasValue)
                        {
                            route.Driver = _drivers.FirstOrDefault(d => d.Id == route.DriverId.Value);
                        }

                        // Обновляем выполненные заявки
                        route.UpdateCompletedRequests(_allRequests.ToList());

                        _routes.Add(route);
                    }

                    UpdateStats();
                });
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Ошибка загрузки маршрутов: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        // Обновление статистики
        private void UpdateStats()
        {
            OnPropertyChanged(nameof(TotalRoutes));
            OnPropertyChanged(nameof(ActiveRoutes));
            OnPropertyChanged(nameof(CompletedRoutes));
            OnPropertyChanged(nameof(TotalDistance));
            OnPropertyChanged(nameof(FilteredRoutes));
        }

        // Применение фильтров
        private void ApplyFilter()
        {
            OnPropertyChanged(nameof(FilteredRoutes));
        }

        // Создание маршрута
        // В RoutesViewModel.cs добавьте или обновите метод CreateRouteAsync:

        private async Task CreateRouteAsync()
        {
            if (!_currentUser.CanCreateRoutes)
            {
                MessageBox.Show("У вас нет прав для создания маршрутов", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new RouteDialogWindow(_vehicles, _drivers, _availableRequests);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    int newId = await _databaseService.AddRouteAsync(dialog.Route);
                    dialog.Route.Id = newId;

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        _routes.Add(dialog.Route);
                        UpdateStats();
                    });

                    MessageBox.Show($"✅ Маршрут '{dialog.Route.Name}' успешно создан\n" +
                                   $"Расстояние: {dialog.Route.DistanceKm:N1} км\n" +
                                   $"Заявок в маршруте: {dialog.Route.RequestIds.Count}",
                                   "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        // Обновите метод EditRouteAsync аналогично

        // Редактирование маршрута
        private async Task EditRouteAsync()
        {
            if (SelectedRoute == null) return;

            if (!_currentUser.CanEditRoutes)
            {
                MessageBox.Show("У вас нет прав для редактирования маршрутов", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new RouteDialogWindow(_vehicles, _drivers, _availableRequests, SelectedRoute);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    await _databaseService.UpdateRouteAsync(dialog.Route);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        var index = _routes.IndexOf(SelectedRoute);
                        _routes[index] = dialog.Route;
                        UpdateStats();
                    });

                    MessageBox.Show($"✅ Маршрут '{dialog.Route.Name}' успешно обновлен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        // Удаление маршрута
        private async Task DeleteRouteAsync()
        {
            if (SelectedRoute == null) return;

            if (!_currentUser.CanDeleteRoutes)
            {
                MessageBox.Show("У вас нет прав для удаления маршрутов", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить маршрут '{SelectedRoute.Name}'?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    await _databaseService.DeleteRouteAsync(SelectedRoute.Id);

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        _routes.Remove(SelectedRoute);
                        UpdateStats();
                    });

                    MessageBox.Show($"✅ Маршрут удален", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        // Просмотр деталей маршрута
        private void ViewRouteDetails()
        {
            if (SelectedRoute == null) return;

            string status = SelectedRoute.Status == "Formed" ? "Сформирован" :
                            SelectedRoute.Status == "InProgress" ? "В пути" :
                            SelectedRoute.Status == "Completed" ? "Завершен" :
                            SelectedRoute.Status == "Cancelled" ? "Отменен" : SelectedRoute.Status;

            string vehicleName = SelectedRoute.Vehicle != null ?
                $"{SelectedRoute.Vehicle.Make} {SelectedRoute.Vehicle.Model} ({SelectedRoute.Vehicle.LicensePlate})" :
                "Не назначен";

            string driverName = SelectedRoute.Driver != null ?
                SelectedRoute.Driver.FullName : "Не назначен";

            string requestsInfo = "Нет заявок";
            if (SelectedRoute.RequestIds != null && SelectedRoute.RequestIds.Any())
            {
                var completedCount = SelectedRoute.CompletedRequestsCount;
                var totalCount = SelectedRoute.TotalRequestsCount;
                requestsInfo = $"Выполнено: {completedCount} из {totalCount} ({SelectedRoute.ProgressPercentage:F0}%)";
            }

            MessageBox.Show(
                $"📋 ИНФОРМАЦИЯ О МАРШРУТЕ\n\n" +
                $"ID: {SelectedRoute.Id}\n" +
                $"Название: {SelectedRoute.Name}\n" +
                $"Дата: {SelectedRoute.Date:dd.MM.yyyy}\n" +
                $"Расстояние: {SelectedRoute.DistanceKm} км\n" +
                $"Статус: {status}\n" +
                $"Точек: {SelectedRoute.TotalRequestsCount}\n" +
                $"{requestsInfo}\n" +
                $"Транспорт: {vehicleName}\n" +
                $"Водитель: {driverName}",
                "Детали маршрута", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Экспорт отчета
        private void ExportRoutes()
        {
            try
            {
                var report = new StringBuilder();
                report.AppendLine("ОТЧЕТ ПО МАРШРУТАМ");
                report.AppendLine($"Период: {_startDate:dd.MM.yyyy} - {_endDate:dd.MM.yyyy}");
                report.AppendLine($"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}");
                report.AppendLine("=".PadRight(60, '='));

                foreach (var route in FilteredRoutes)
                {
                    string status = route.Status == "Formed" ? "Сформирован" :
                                    route.Status == "InProgress" ? "В пути" :
                                    route.Status == "Completed" ? "Завершен" :
                                    route.Status == "Cancelled" ? "Отменен" : route.Status;

                    report.AppendLine($"Маршрут: {route.Name}");
                    report.AppendLine($"Дата: {route.Date:dd.MM.yyyy}");
                    report.AppendLine($"Расстояние: {route.DistanceKm} км");
                    report.AppendLine($"Статус: {status}");
                    report.AppendLine($"Точек: {route.TotalRequestsCount}, выполнено: {route.CompletedRequestsCount} ({route.ProgressPercentage:F0}%)");
                    report.AppendLine("-".PadRight(40, '-'));
                }

                report.AppendLine("=".PadRight(60, '='));
                report.AppendLine($"ИТОГО:");
                report.AppendLine($"Всего маршрутов: {FilteredRoutes.Count}");
                report.AppendLine($"Активных: {ActiveRoutes}");
                report.AppendLine($"Завершенных: {CompletedRoutes}");
                report.AppendLine($"Общее расстояние: {TotalDistance} км");

                string fileName = $"Routes_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string filePath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);

                System.IO.File.WriteAllText(filePath, report.ToString(), Encoding.UTF8);

                MessageBox.Show($"✅ Отчет сохранен: {fileName}", "Экспорт",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Методы для водителя
        private async Task StartRoute()
        {
            if (SelectedRoute == null) return;

            var result = MessageBox.Show($"Начать маршрут '{SelectedRoute.Name}'?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    // Обновляем статус маршрута
                    SelectedRoute.Status = "InProgress";
                    await _databaseService.UpdateRouteAsync(SelectedRoute);

                    // Обновляем статус всех заявок в маршруте
                    foreach (var requestId in SelectedRoute.RequestIds)
                    {
                        await _databaseService.UpdateRequestStatusAsync(requestId, "InRoute");

                        // Обновляем в локальной коллекции
                        var request = _allRequests.FirstOrDefault(r => r.Id == requestId);
                        if (request != null)
                        {
                            request.Status = "InRoute";
                        }
                    }

                    // Обновляем CompletedRequestIds в маршруте
                    SelectedRoute.UpdateCompletedRequests(_allRequests.ToList());

                    UpdateStats();
                    LoadRequestsForSelectedRoute();

                    MessageBox.Show("✅ Маршрут начат! Следуйте по точкам.", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }
        public ICommand ShowRouteRequestsCommand
        {
            get
            {
                if (_showRouteRequestsCommand == null)
                {
                    _showRouteRequestsCommand = new RelayCommand(
                        async param => await ShowRouteRequestsWindow(),
                        param => SelectedRoute != null
                    );
                }
                return _showRouteRequestsCommand;
            }
        }

        private async System.Threading.Tasks.Task ShowRouteRequestsWindow()
        {
            if (SelectedRoute == null) return;

            try
            {
                // Обновляем список всех заявок перед открытием
                await LoadAllRequestsAsync();

                // Открываем окно с заявками
                var window = new RouteRequestsWindow(_databaseService, _currentUser, SelectedRoute, _allRequests);
                window.Owner = Application.Current.MainWindow;
                window.ShowDialog();

                // После закрытия окна обновляем маршруты (статусы могли измениться)
                await LoadRoutesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка при открытии заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task CompleteRequest()
        {
            if (SelectedRequest == null) return;

            var dialog = new CompleteRequestDialog(SelectedRequest);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    // Обновляем заявку в БД
                    await _databaseService.UpdateRequestAsync(SelectedRequest);

                    // Обновляем в коллекции всех заявок
                    var index = _allRequests.IndexOf(SelectedRequest);
                    _allRequests[index] = SelectedRequest;

                    // Обновляем CompletedRequestIds в маршруте
                    if (SelectedRoute != null)
                    {
                        SelectedRoute.UpdateCompletedRequests(_allRequests.ToList());

                        // Обновляем маршрут в БД (если нужно сохранять прогресс)
                        // await _databaseService.UpdateRouteAsync(SelectedRoute);
                    }

                    // Обновляем список заявок для текущего маршрута
                    LoadRequestsForSelectedRoute();

                    // Обновляем отображение
                    OnPropertyChanged(nameof(FilteredRoutes));
                    OnPropertyChanged(nameof(CanCompleteRoute));

                    MessageBox.Show($"✅ Заявка #{SelectedRequest.Id} выполнена! Фактический объем: {SelectedRequest.ActualVolume:N2} м³",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        private async Task CompleteRoute()
        {
            if (SelectedRoute == null) return;

            var result = MessageBox.Show($"Завершить маршрут '{SelectedRoute.Name}'?\n\n" +
                "Все заявки выполнены. Маршрут будет отмечен как завершен.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    // Обновляем статус маршрута
                    SelectedRoute.Status = "Completed";
                    await _databaseService.UpdateRouteAsync(SelectedRoute);

                    // Обновляем CompletedRequestIds в маршруте (на всякий случай)
                    SelectedRoute.UpdateCompletedRequests(_allRequests.ToList());

                    UpdateStats();

                    MessageBox.Show("✅ Маршрут завершен! Спасибо за работу.", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }
    }
}