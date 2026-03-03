using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using GasLogisticsSystem.Models;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.Views;
using System.Windows;
using System.Threading.Tasks;

namespace GasLogisticsSystem.ViewModels
{
    public class RequestsViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;
        private ObservableCollection<Request> _requests;
        private ObservableCollection<Counterparty> _counterparties;
        private Request _selectedRequest;
        private string _searchText;
        private string _statusFilter = "Все";
        private bool _showOnlyUrgent;
        private bool _showOnlySocial;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public RequestsViewModel(DatabaseService databaseService,
                         ObservableCollection<Request> requests,
                         ObservableCollection<Counterparty> counterparties,
                         User currentUser)
        {
            _databaseService = databaseService;
            _requests = requests;
            _counterparties = counterparties;
            _currentUser = currentUser;

            // Инициализация команд с проверкой прав
            AddRequestCommand = new RelayCommand(_ => AddNewRequest(), _ => _currentUser.CanEditRequests);
            EditRequestCommand = new RelayCommand(_ => EditSelectedRequest(),
                _ => SelectedRequest != null && _currentUser.CanEditRequests);
            DeleteRequestCommand = new RelayCommand(_ => DeleteSelectedRequest(),
                _ => SelectedRequest != null && _currentUser.CanDeleteRequests);
            ConfirmRequestCommand = new RelayCommand(_ => ConfirmSelectedRequest(),
                _ => SelectedRequest?.Status == "New" && _currentUser.CanEditRequests);
            CancelRequestCommand = new RelayCommand(_ => CancelSelectedRequest(),
                _ => SelectedRequest?.Status != "Completed" && SelectedRequest?.Status != "Cancelled" && _currentUser.CanEditRequests);
            RefreshCommand = new RelayCommand(_ => RefreshData());

            // Команда для водителя
            MarkAsCompletedCommand = new RelayCommand(async _ => await MarkRequestAsCompleted(),
                _ => CanMarkAsCompleted);

            StatusFilters = new ObservableCollection<string> { "Все", "Новая", "Подтверждена", "На рассмотрении", "В маршруте", "Выполнена", "Отменена" };
        }

        // Свойства
        public ObservableCollection<Request> FilteredRequests
        {
            get
            {
                var query = _requests.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    string search = SearchText.ToLower();
                    query = query.Where(r =>
                        (r.DeliveryAddress?.ToLower().Contains(search) ?? false) ||
                        (GetCounterpartyName(r.CounterpartyId)?.ToLower().Contains(search) ?? false));
                }

                if (StatusFilter != "Все")
                {
                    string englishStatus = GetEnglishStatus(StatusFilter);
                    query = query.Where(r => r.Status == englishStatus);
                }

                if (ShowOnlyUrgent)
                {
                    query = query.Where(r => r.IsUrgent);
                }

                if (ShowOnlySocial)
                {
                    query = query.Where(r => r.IsSociallySignificant);
                }

                return new ObservableCollection<Request>(query.OrderByDescending(r => r.RequestDate));
            }
        }

        public Request SelectedRequest
        {
            get => _selectedRequest;
            set { _selectedRequest = value; OnPropertyChanged(nameof(SelectedRequest)); }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(FilteredRequests));
            }
        }

        public string StatusFilter
        {
            get => _statusFilter;
            set
            {
                _statusFilter = value;
                OnPropertyChanged(nameof(StatusFilter));
                OnPropertyChanged(nameof(FilteredRequests));
            }
        }

        public bool ShowOnlyUrgent
        {
            get => _showOnlyUrgent;
            set
            {
                _showOnlyUrgent = value;
                OnPropertyChanged(nameof(ShowOnlyUrgent));
                OnPropertyChanged(nameof(FilteredRequests));
            }
        }

        public bool ShowOnlySocial
        {
            get => _showOnlySocial;
            set
            {
                _showOnlySocial = value;
                OnPropertyChanged(nameof(ShowOnlySocial));
                OnPropertyChanged(nameof(FilteredRequests));
            }
        }

        // Для водителя
        public bool CanMarkAsCompleted => _currentUser.IsDriver &&
                                           SelectedRequest != null &&
                                           SelectedRequest.Status == "InRoute";

        public ObservableCollection<string> StatusFilters { get; }

        // Видимость кнопок
        public bool CanAdd => _currentUser.CanEditRequests;
        public bool CanEdit => _currentUser.CanEditRequests;
        public bool CanDelete => _currentUser.CanDeleteRequests;

        // Команды
        public ICommand AddRequestCommand { get; }
        public ICommand EditRequestCommand { get; }
        public ICommand DeleteRequestCommand { get; }
        public ICommand ConfirmRequestCommand { get; }
        public ICommand CancelRequestCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand MarkAsCompletedCommand { get; } // Для водителя

        // Вспомогательные методы
        private string GetEnglishStatus(string russianStatus)
        {
            if (russianStatus == "Новая")
                return "New";
            else if (russianStatus == "Подтверждена")
                return "Confirmed";
            else if (russianStatus == "На рассмотрении")
                return "UnderReview";
            else if (russianStatus == "В маршруте")
                return "InRoute";
            else if (russianStatus == "Выполнена")
                return "Completed";
            else if (russianStatus == "Отменена")
                return "Cancelled";
            else
                return russianStatus;
        }

        private string GetCounterpartyName(int counterpartyId)
        {
            var counterparty = _counterparties.FirstOrDefault(c => c.Id == counterpartyId);
            return counterparty?.Name ?? "Unknown";
        }

        private void LoadRequests()
        {
            OnPropertyChanged(nameof(FilteredRequests));
        }

        // Методы для работы с данными
        private async void RefreshData()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var requests = await _databaseService.GetAllRequestsAsync();

                _requests.Clear();
                foreach (var r in requests)
                {
                    _requests.Add(r);
                }

                OnPropertyChanged(nameof(FilteredRequests));
                MessageBox.Show("Данные обновлены", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        private async void AddNewRequest()
        {
            if (!_currentUser.CanEditRequests)
            {
                MessageBox.Show("У вас нет прав для создания заявок", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new RequestDialogWindow(_counterparties);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    var newId = await _databaseService.AddRequestAsync(dialog.Request);
                    dialog.Request.Id = newId;
                    _requests.Add(dialog.Request);
                    OnPropertyChanged(nameof(FilteredRequests));

                    MessageBox.Show("✅ Заявка успешно создана", "Успех",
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

        private async void EditSelectedRequest()
        {
            if (SelectedRequest == null) return;

            if (!_currentUser.CanEditRequests)
            {
                MessageBox.Show("У вас нет прав для редактирования заявок", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new RequestDialogWindow(_counterparties, SelectedRequest);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    await _databaseService.UpdateRequestAsync(dialog.Request);

                    var index = _requests.IndexOf(SelectedRequest);
                    _requests[index] = dialog.Request;
                    OnPropertyChanged(nameof(FilteredRequests));

                    MessageBox.Show("✅ Заявка обновлена", "Успех",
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

        private async void DeleteSelectedRequest()
        {
            if (SelectedRequest == null) return;

            if (!_currentUser.CanDeleteRequests)
            {
                MessageBox.Show("У вас нет прав для удаления заявок", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить заявку #{SelectedRequest.Id}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    await _databaseService.DeleteRequestAsync(SelectedRequest.Id);
                    _requests.Remove(SelectedRequest);
                    OnPropertyChanged(nameof(FilteredRequests));

                    MessageBox.Show("✅ Заявка удалена", "Успех",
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

        private async void ConfirmSelectedRequest()
        {
            if (SelectedRequest == null) return;

            if (!_currentUser.CanEditRequests)
            {
                MessageBox.Show("У вас нет прав для подтверждения заявок", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                await _databaseService.OpenConnectionAsync();

                var canSupply = await _databaseService.CanSupplyToCounterpartyAsync(SelectedRequest.CounterpartyId);

                if (!canSupply)
                {
                    SelectedRequest.Status = "UnderReview";
                    MessageBox.Show("⚠️ Контрагент имеет задолженность. Заявка отправлена на рассмотрение.",
                        "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                else
                {
                    SelectedRequest.Status = "Confirmed";
                }

                await _databaseService.UpdateRequestStatusAsync(SelectedRequest.Id, SelectedRequest.Status);

                var index = _requests.IndexOf(SelectedRequest);
                _requests[index] = SelectedRequest;
                OnPropertyChanged(nameof(FilteredRequests));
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

        private async void CancelSelectedRequest()
        {
            if (SelectedRequest == null) return;

            if (!_currentUser.CanEditRequests)
            {
                MessageBox.Show("У вас нет прав для отмены заявок", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Отменить заявку #{SelectedRequest.Id}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    SelectedRequest.Status = "Cancelled";
                    await _databaseService.UpdateRequestStatusAsync(SelectedRequest.Id, "Cancelled");

                    var index = _requests.IndexOf(SelectedRequest);
                    _requests[index] = SelectedRequest;
                    OnPropertyChanged(nameof(FilteredRequests));

                    MessageBox.Show("✅ Заявка отменена", "Успех",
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

        // Метод для водителя - отметить заявку как выполненную
        private async Task MarkRequestAsCompleted()
        {
            if (SelectedRequest == null) return;

            var result = MessageBox.Show($"Отметить заявку #{SelectedRequest.Id} как выполненную?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    SelectedRequest.Status = "Completed";
                    SelectedRequest.ActualVolume = SelectedRequest.RequestedVolume; // Или можно запросить фактический объем
                    await _databaseService.UpdateRequestAsync(SelectedRequest);

                    var index = _requests.IndexOf(SelectedRequest);
                    _requests[index] = SelectedRequest;
                    OnPropertyChanged(nameof(FilteredRequests));

                    MessageBox.Show("✅ Заявка отмечена как выполненная", "Успех",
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