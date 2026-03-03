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
    public class CounterpartiesViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;
        private ObservableCollection<Counterparty> _counterparties;
        private Counterparty _selectedCounterparty;
        private string _searchText;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // Конструктор с 3 параметрами
        public CounterpartiesViewModel(DatabaseService databaseService,
                                        ObservableCollection<Counterparty> counterparties,
                                        User currentUser)
        {
            _databaseService = databaseService;
            _counterparties = counterparties;
            _currentUser = currentUser;

            AddCounterpartyCommand = new RelayCommand(_ => AddCounterparty(), _ => _currentUser.CanEditCounterparties);
            EditCounterpartyCommand = new RelayCommand(_ => EditCounterparty(),
                _ => SelectedCounterparty != null && _currentUser.CanEditCounterparties);
            DeleteCounterpartyCommand = new RelayCommand(_ => DeleteCounterparty(),
                _ => SelectedCounterparty != null && _currentUser.CanDeleteRequests);
            RefreshCommand = new RelayCommand(async _ => await RefreshData());
            ExportCommand = new RelayCommand(_ => ExportToExcel(), _ => _currentUser.CanViewCounterparties);

            // АВТОМАТИЧЕСКИ ОБНОВЛЯЕМ ДАННЫЕ ПРИ СОЗДАНИИ ViewModel
            _ = RefreshData();
        }

        public ObservableCollection<Counterparty> FilteredCounterparties
        {
            get
            {
                if (string.IsNullOrWhiteSpace(SearchText))
                    return _counterparties;

                string search = SearchText.ToLower();
                return new ObservableCollection<Counterparty>(
                    _counterparties.Where(c =>
                        (c.Name?.ToLower().Contains(search) ?? false) ||
                        (c.Inn?.ToLower().Contains(search) ?? false) ||
                        (c.Phone?.ToLower().Contains(search) ?? false))
                );
            }
        }

        public Counterparty SelectedCounterparty
        {
            get => _selectedCounterparty;
            set { _selectedCounterparty = value; OnPropertyChanged(nameof(SelectedCounterparty)); }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(FilteredCounterparties));
            }
        }

        // Видимость кнопок
        public bool CanAdd => _currentUser.CanEditCounterparties;
        public bool CanEdit => _currentUser.CanEditCounterparties;
        public bool CanDelete => _currentUser.CanDeleteRequests;
        public bool CanExport => _currentUser.CanViewCounterparties;

        // Команды
        public ICommand AddCounterpartyCommand { get; }
        public ICommand EditCounterpartyCommand { get; }
        public ICommand DeleteCounterpartyCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand ExportCommand { get; }

        private async Task RefreshData()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var counterparties = await _databaseService.GetAllCounterpartiesAsync();

                _counterparties.Clear();
                foreach (var c in counterparties.OrderBy(c => c.Name))
                {
                    _counterparties.Add(c);
                }

                // ЯВНО УВЕДОМЛЯЕМ ОБ ИЗМЕНЕНИИ
                OnPropertyChanged(nameof(FilteredCounterparties));

                System.Diagnostics.Debug.WriteLine($"✅ Загружено {_counterparties.Count} контрагентов");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Ошибка загрузки: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        private async void AddCounterparty()
        {
            if (!_currentUser.CanEditCounterparties)
            {
                MessageBox.Show("У вас нет прав для добавления контрагентов", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new CounterpartyDialog();
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    var newId = await _databaseService.AddCounterpartyAsync(dialog.Counterparty);
                    dialog.Counterparty.Id = newId;
                    _counterparties.Add(dialog.Counterparty);
                    OnPropertyChanged(nameof(FilteredCounterparties));

                    MessageBox.Show("Контрагент успешно добавлен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        private async void EditCounterparty()
        {
            if (SelectedCounterparty == null) return;

            if (!_currentUser.CanEditCounterparties)
            {
                MessageBox.Show("У вас нет прав для редактирования контрагентов", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new CounterpartyDialog(SelectedCounterparty);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    await _databaseService.UpdateCounterpartyAsync(dialog.Counterparty);

                    var index = _counterparties.IndexOf(SelectedCounterparty);
                    _counterparties[index] = dialog.Counterparty;
                    OnPropertyChanged(nameof(FilteredCounterparties));

                    MessageBox.Show("Контрагент обновлен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        private async void DeleteCounterparty()
        {
            if (SelectedCounterparty == null) return;

            if (!_currentUser.CanDeleteRequests)
            {
                MessageBox.Show("У вас нет прав для удаления контрагентов", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить контрагента {SelectedCounterparty.Name}?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    await _databaseService.DeleteCounterpartyAsync(SelectedCounterparty.Id);

                    _counterparties.Remove(SelectedCounterparty);
                    OnPropertyChanged(nameof(FilteredCounterparties));

                    MessageBox.Show("Контрагент удален", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        private void ExportToExcel()
        {
            MessageBox.Show("Экспорт в Excel будет доступен позже", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}