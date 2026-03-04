using GasLogisticsSystem.Models;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.ViewModels;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace GasLogisticsSystem.Views
{
    public partial class RouteRequestsWindow : Window, INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;
        private Route _route;
        private Request _selectedRequest;
        private ObservableCollection<Request> _routeRequests;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public RouteRequestsWindow(DatabaseService databaseService, User currentUser, Route route, ObservableCollection<Request> allRequests)
        {
            InitializeComponent();

            _databaseService = databaseService;
            _currentUser = currentUser;
            _route = route;

            // Формируем информацию о маршруте
            RouteInfo = $"Маршрут: {route.Name} (ID: {route.Id}) - Дата: {route.Date:dd.MM.yyyy}";

            // Загружаем заявки для этого маршрута
            RouteRequests = new ObservableCollection<Request>();

            if (route.RequestIds != null && route.RequestIds.Any())
            {
                var requests = allRequests.Where(r => route.RequestIds.Contains(r.Id)).ToList();

                int order = 1;
                foreach (var req in requests)
                {
                    req.Order = order++;
                    RouteRequests.Add(req);
                }
            }

            // Статистика
            UpdateStatistics();

            DataContext = this;
        }

        public string RouteInfo { get; set; }

        private int _totalRequests;
        public int TotalRequests
        {
            get => _totalRequests;
            set
            {
                _totalRequests = value;
                OnPropertyChanged(nameof(TotalRequests));
            }
        }

        private int _completedRequests;
        public int CompletedRequests
        {
            get => _completedRequests;
            set
            {
                _completedRequests = value;
                OnPropertyChanged(nameof(CompletedRequests));
            }
        }

        public ObservableCollection<Request> RouteRequests
        {
            get => _routeRequests;
            set
            {
                _routeRequests = value;
                OnPropertyChanged(nameof(RouteRequests));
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
                // Явно вызываем обновление состояния команды
                CommandManager.InvalidateRequerySuggested();

                System.Diagnostics.Debug.WriteLine($"SelectedRequest изменен: {(value != null ? value.Id.ToString() : "null")}");
            }
        }

        public bool IsDriver => _currentUser != null && _currentUser.IsDriver;

        public bool CanCompleteRequest => SelectedRequest != null && SelectedRequest.Status != "Completed";

        private ICommand _completeRequestCommand;
        public ICommand CompleteRequestCommand
        {
            get
            {
                if (_completeRequestCommand == null)
                {
                    _completeRequestCommand = new RelayCommand(
                        async param => await CompleteRequest(param),
                        param => CanCompleteRequest
                    );
                }
                return _completeRequestCommand;
            }
        }

        private void UpdateStatistics()
        {
            TotalRequests = RouteRequests?.Count ?? 0;
            CompletedRequests = RouteRequests?.Count(r => r.Status == "Completed") ?? 0;
        }

        private async System.Threading.Tasks.Task CompleteRequest(object parameter)
        {
            Request requestToComplete = null;

            // Проверяем, передан ли параметр (из CommandParameter)
            if (parameter is Request req)
            {
                requestToComplete = req;
                System.Diagnostics.Debug.WriteLine($"CompleteRequest получил параметр: заявка ID={req.Id}");
            }
            // Если параметр не передан, используем SelectedRequest
            else if (SelectedRequest != null)
            {
                requestToComplete = SelectedRequest;
                System.Diagnostics.Debug.WriteLine($"CompleteRequest использует SelectedRequest: заявка ID={SelectedRequest.Id}");
            }

            if (requestToComplete == null)
            {
                MessageBox.Show("Выберите заявку из списка", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (requestToComplete.Status == "Completed")
            {
                MessageBox.Show("Эта заявка уже выполнена", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new CompleteRequestDialog(requestToComplete);
            dialog.Owner = this;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    await _databaseService.UpdateRequestAsync(requestToComplete);

                    // Обновляем в коллекции
                    var index = RouteRequests.IndexOf(requestToComplete);
                    if (index >= 0)
                    {
                        RouteRequests[index] = requestToComplete;
                    }

                    // Обновляем статистику
                    UpdateStatistics();

                    // Обновляем DataGrid
                    RequestsDataGrid.Items.Refresh();

                    // Сбрасываем выделение
                    SelectedRequest = null;

                    MessageBox.Show($"✅ Заявка #{requestToComplete.Id} выполнена! Фактический объем: {requestToComplete.ActualVolume:N2} м³",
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

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void RequestsDataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"SelectionChanged: SelectedRequest = {(SelectedRequest != null ? SelectedRequest.Id.ToString() : "null")}");
        }

        private void RequestsDataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (SelectedRequest != null && IsDriver && SelectedRequest.Status != "Completed")
            {
                CompleteRequestCommand.Execute(SelectedRequest);
            }
        }
    }
}