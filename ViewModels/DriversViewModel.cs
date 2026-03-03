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
    public class DriversViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;
        private ObservableCollection<Driver> _drivers;
        private Driver _selectedDriver;
        private string _searchText;
        private bool _showOnlyAvailable;
        private string _selectedCategory;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // ПУБЛИЧНОЕ СВОЙСТВО ДЛЯ ДОСТУПА К КОЛЛЕКЦИИ
        public ObservableCollection<Driver> Drivers
        {
            get => _drivers;
            set
            {
                _drivers = value;
                OnPropertyChanged(nameof(Drivers));
                OnPropertyChanged(nameof(FilteredDrivers));
            }
        }

        // Конструктор с 3 параметрами
        public DriversViewModel(DatabaseService databaseService,
                                 ObservableCollection<Driver> drivers,
                                 User currentUser)
        {
            _databaseService = databaseService;
            _drivers = drivers;
            _currentUser = currentUser;

            AddDriverCommand = new RelayCommand(_ => AddDriver(), _ => _currentUser.CanEditDrivers);
            EditDriverCommand = new RelayCommand(_ => EditDriver(),
                _ => SelectedDriver != null && _currentUser.CanEditDrivers);
            DeleteDriverCommand = new RelayCommand(_ => DeleteDriver(),
                _ => SelectedDriver != null && _currentUser.CanDeleteRequests);
            RefreshCommand = new RelayCommand(async _ => await RefreshData());

            // АВТОМАТИЧЕСКИ ОБНОВЛЯЕМ ДАННЫЕ ПРИ СОЗДАНИИ ViewModel
            if (_drivers == null || _drivers.Count == 0)
            {
                System.Diagnostics.Debug.WriteLine("DriversViewModel: данные пусты, выполняем загрузку");
                _ = RefreshData();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"DriversViewModel: данные уже загружены ({_drivers.Count} записей)");
                OnPropertyChanged(nameof(FilteredDrivers));
            }
        }

        public ObservableCollection<Driver> FilteredDrivers
        {
            get
            {
                var query = _drivers.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    string search = SearchText.ToLower();
                    query = query.Where(d =>
                        (d.FullName?.ToLower().Contains(search) ?? false) ||
                        (d.Phone?.ToLower().Contains(search) ?? false));
                }

                if (ShowOnlyAvailable)
                {
                    query = query.Where(d => d.IsAvailable);
                }

                if (!string.IsNullOrWhiteSpace(SelectedCategory) && SelectedCategory != "Все")
                {
                    query = query.Where(d => d.LicenseCategory == SelectedCategory);
                }

                return new ObservableCollection<Driver>(query.OrderBy(d => d.FullName));
            }
        }

        public Driver SelectedDriver
        {
            get => _selectedDriver;
            set { _selectedDriver = value; OnPropertyChanged(nameof(SelectedDriver)); }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(FilteredDrivers));
            }
        }

        public bool ShowOnlyAvailable
        {
            get => _showOnlyAvailable;
            set
            {
                _showOnlyAvailable = value;
                OnPropertyChanged(nameof(ShowOnlyAvailable));
                OnPropertyChanged(nameof(FilteredDrivers));
            }
        }

        public string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                _selectedCategory = value;
                OnPropertyChanged(nameof(SelectedCategory));
                OnPropertyChanged(nameof(FilteredDrivers));
            }
        }

        public ObservableCollection<string> LicenseCategories { get; } =
            new ObservableCollection<string> { "Все", "B", "C", "D", "E", "B,C", "C,E", "B,C,E" };

        // Видимость кнопок
        public bool CanAdd => _currentUser.CanEditDrivers;
        public bool CanEdit => _currentUser.CanEditDrivers;
        public bool CanDelete => _currentUser.CanDeleteRequests;

        public ICommand AddDriverCommand { get; }
        public ICommand EditDriverCommand { get; }
        public ICommand DeleteDriverCommand { get; }
        public ICommand RefreshCommand { get; }

        private async Task RefreshData()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var drivers = await _databaseService.GetAllDriversAsync();

                _drivers.Clear();
                foreach (var d in drivers)
                {
                    _drivers.Add(d);
                }

                // ЯВНО УВЕДОМЛЯЕМ ОБ ИЗМЕНЕНИИ
                OnPropertyChanged(nameof(FilteredDrivers));
                OnPropertyChanged(nameof(Drivers));

                System.Diagnostics.Debug.WriteLine($"✅ DriversViewModel: загружено {_drivers.Count} водителей");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ DriversViewModel ошибка: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        private async void AddDriver()
        {
            if (!_currentUser.CanEditDrivers)
            {
                MessageBox.Show("У вас нет прав для добавления водителей", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new DriverDialog();
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    int newId = await _databaseService.AddDriverAsync(dialog.Driver);
                    dialog.Driver.Id = newId;

                    _drivers.Add(dialog.Driver);
                    OnPropertyChanged(nameof(FilteredDrivers));
                    OnPropertyChanged(nameof(Drivers));

                    MessageBox.Show("Водитель успешно добавлен", "Успех",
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

        private async void EditDriver()
        {
            if (SelectedDriver == null) return;

            if (!_currentUser.CanEditDrivers)
            {
                MessageBox.Show("У вас нет прав для редактирования водителей", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new DriverDialog(SelectedDriver);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    await _databaseService.UpdateDriverAsync(dialog.Driver);

                    var index = _drivers.IndexOf(SelectedDriver);
                    _drivers[index] = dialog.Driver;
                    OnPropertyChanged(nameof(FilteredDrivers));
                    OnPropertyChanged(nameof(Drivers));

                    MessageBox.Show("Водитель обновлен", "Успех",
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

        private async void DeleteDriver()
        {
            if (SelectedDriver == null) return;

            if (!_currentUser.CanDeleteRequests)
            {
                MessageBox.Show("У вас нет прав для удаления водителей", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить водителя {SelectedDriver.FullName}?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();
                    await _databaseService.DeleteDriverAsync(SelectedDriver.Id);

                    _drivers.Remove(SelectedDriver);
                    OnPropertyChanged(nameof(FilteredDrivers));
                    OnPropertyChanged(nameof(Drivers));

                    MessageBox.Show("Водитель удален", "Успех",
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
    }
}