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
    public class VehiclesViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;
        private ObservableCollection<Vehicle> _vehicles;
        private Vehicle _selectedVehicle;
        private string _searchText;
        private bool _showOnlyAvailable;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // ПУБЛИЧНОЕ СВОЙСТВО ДЛЯ ДОСТУПА К КОЛЛЕКЦИИ
        public ObservableCollection<Vehicle> Vehicles
        {
            get => _vehicles;
            set
            {
                _vehicles = value;
                OnPropertyChanged(nameof(Vehicles));
                OnPropertyChanged(nameof(FilteredVehicles));
            }
        }

        // ЕДИНСТВЕННЫЙ КОНСТРУКТОР с 3 параметрами
        public VehiclesViewModel(DatabaseService databaseService,
                                 ObservableCollection<Vehicle> vehicles,
                                 User currentUser)
        {
            _databaseService = databaseService;
            _vehicles = vehicles;
            _currentUser = currentUser;

            AddVehicleCommand = new RelayCommand(_ => AddVehicle(), _ => _currentUser.CanEditVehicles);
            EditVehicleCommand = new RelayCommand(_ => EditVehicle(),
                _ => SelectedVehicle != null && _currentUser.CanEditVehicles);
            DeleteVehicleCommand = new RelayCommand(_ => DeleteVehicle(),
                _ => SelectedVehicle != null && _currentUser.CanDeleteRequests);
            RefreshCommand = new RelayCommand(async _ => await RefreshData());

            // АВТОМАТИЧЕСКИ ОБНОВЛЯЕМ ДАННЫЕ ПРИ СОЗДАНИИ ViewModel
            if (_vehicles == null || _vehicles.Count == 0)
            {
                System.Diagnostics.Debug.WriteLine("VehiclesViewModel: данные пусты, выполняем загрузку");
                _ = RefreshData();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"VehiclesViewModel: данные уже загружены ({_vehicles.Count} записей)");
                OnPropertyChanged(nameof(FilteredVehicles));
            }
        }

        public ObservableCollection<Vehicle> FilteredVehicles
        {
            get
            {
                var query = _vehicles.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    string search = SearchText.ToLower();
                    query = query.Where(v =>
                        (v.LicensePlate?.ToLower().Contains(search) ?? false) ||
                        (v.Make?.ToLower().Contains(search) ?? false) ||
                        (v.Model?.ToLower().Contains(search) ?? false));
                }

                if (ShowOnlyAvailable)
                {
                    query = query.Where(v => v.IsAvailable);
                }

                return new ObservableCollection<Vehicle>(query.OrderBy(v => v.LicensePlate));
            }
        }

        public Vehicle SelectedVehicle
        {
            get => _selectedVehicle;
            set { _selectedVehicle = value; OnPropertyChanged(nameof(SelectedVehicle)); }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                OnPropertyChanged(nameof(FilteredVehicles));
            }
        }

        public bool ShowOnlyAvailable
        {
            get => _showOnlyAvailable;
            set
            {
                _showOnlyAvailable = value;
                OnPropertyChanged(nameof(ShowOnlyAvailable));
                OnPropertyChanged(nameof(FilteredVehicles));
            }
        }

        // Видимость кнопок
        public bool CanAdd => _currentUser.CanEditVehicles;
        public bool CanEdit => _currentUser.CanEditVehicles;
        public bool CanDelete => _currentUser.CanDeleteRequests;

        public ICommand AddVehicleCommand { get; }
        public ICommand EditVehicleCommand { get; }
        public ICommand DeleteVehicleCommand { get; }
        public ICommand RefreshCommand { get; }

        private async Task RefreshData()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var vehicles = await _databaseService.GetAllVehiclesAsync();

                _vehicles.Clear();
                foreach (var v in vehicles)
                {
                    _vehicles.Add(v);
                }

                // ЯВНО УВЕДОМЛЯЕМ ОБ ИЗМЕНЕНИИ
                OnPropertyChanged(nameof(FilteredVehicles));
                OnPropertyChanged(nameof(Vehicles));

                System.Diagnostics.Debug.WriteLine($"✅ VehiclesViewModel: загружено {_vehicles.Count} единиц транспорта");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ VehiclesViewModel ошибка: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        private async void AddVehicle()
        {
            if (!_currentUser.CanEditVehicles)
            {
                MessageBox.Show("У вас нет прав для добавления транспорта", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new VehicleDialog();
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    int newId = await _databaseService.AddVehicleAsync(dialog.Vehicle);
                    dialog.Vehicle.Id = newId;

                    _vehicles.Add(dialog.Vehicle);
                    OnPropertyChanged(nameof(FilteredVehicles));
                    OnPropertyChanged(nameof(Vehicles));

                    MessageBox.Show($"Транспорт успешно добавлен", "Успех",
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

        private async void EditVehicle()
        {
            if (SelectedVehicle == null) return;

            if (!_currentUser.CanEditVehicles)
            {
                MessageBox.Show("У вас нет прав для редактирования транспорта", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dialog = new VehicleDialog(SelectedVehicle);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    await _databaseService.UpdateVehicleAsync(dialog.Vehicle);

                    var index = _vehicles.IndexOf(SelectedVehicle);
                    _vehicles[index] = dialog.Vehicle;
                    OnPropertyChanged(nameof(FilteredVehicles));
                    OnPropertyChanged(nameof(Vehicles));

                    MessageBox.Show("Транспорт обновлен", "Успех",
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

        private async void DeleteVehicle()
        {
            if (SelectedVehicle == null) return;

            if (!_currentUser.CanDeleteRequests)
            {
                MessageBox.Show("У вас нет прав для удаления транспорта", "Доступ запрещен",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить транспорт {SelectedVehicle.Make} {SelectedVehicle.Model}?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    await _databaseService.DeleteVehicleAsync(SelectedVehicle.Id);

                    _vehicles.Remove(SelectedVehicle);
                    OnPropertyChanged(nameof(FilteredVehicles));
                    OnPropertyChanged(nameof(Vehicles));

                    MessageBox.Show("Транспорт удален", "Успех",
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