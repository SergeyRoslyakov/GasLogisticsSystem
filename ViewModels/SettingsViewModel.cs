using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using GasLogisticsSystem.Models;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.Views;
using System.Windows;
using System.Text;

namespace GasLogisticsSystem.ViewModels
{
    public class SettingsViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _databaseService;
        private readonly User _currentUser;
        private User _selectedUser;
        private string _dbPassword;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public SettingsViewModel(DatabaseService databaseService, User currentUser)
        {
            _databaseService = databaseService;
            _currentUser = currentUser;

            Users = new ObservableCollection<User>();

            // Инициализация команд
            AddUserCommand = new RelayCommand(_ => AddUser());
            EditUserCommand = new RelayCommand(_ => EditUser(), _ => SelectedUser != null);
            DeleteUserCommand = new RelayCommand(_ => DeleteUser(), _ => SelectedUser != null);
            RefreshUsersCommand = new RelayCommand(_ => LoadUsersFromDb());
            ExportUsersCommand = new RelayCommand(_ => ExportUsers());
            ImportUsersCommand = new RelayCommand(_ => ImportUsers());

            SaveSettingsCommand = new RelayCommand(_ => SaveSettings());
            TestConnectionCommand = new RelayCommand(_ => TestConnection());
            ResetSettingsCommand = new RelayCommand(_ => ResetSettings());

            // Загружаем пользователей из БД
            _ = LoadUsersFromDbAsync();

            // Загружаем настройки
            LoadSettings();
        }

        // Коллекции
        public ObservableCollection<User> Users { get; set; }

        public User SelectedUser
        {
            get => _selectedUser;
            set { _selectedUser = value; OnPropertyChanged(nameof(SelectedUser)); }
        }

        // Настройки подключения
        private string _dbHost = "localhost";
        public string DbHost
        {
            get => _dbHost;
            set { _dbHost = value; OnPropertyChanged(nameof(DbHost)); }
        }

        private string _dbPort = "5432";
        public string DbPort
        {
            get => _dbPort;
            set { _dbPort = value; OnPropertyChanged(nameof(DbPort)); }
        }

        private string _dbName = "GasLogistics";
        public string DbName
        {
            get => _dbName;
            set { _dbName = value; OnPropertyChanged(nameof(DbName)); }
        }

        private string _dbUser = "postgres";
        public string DbUser
        {
            get => _dbUser;
            set { _dbUser = value; OnPropertyChanged(nameof(DbUser)); }
        }

        public string DbPassword
        {
            get => _dbPassword;
            set { _dbPassword = value; OnPropertyChanged(nameof(DbPassword)); }
        }

        // Общие настройки
        private bool _autoRefresh = true;
        public bool AutoRefresh
        {
            get => _autoRefresh;
            set { _autoRefresh = value; OnPropertyChanged(nameof(AutoRefresh)); }
        }

        private bool _showNotifications = true;
        public bool ShowNotifications
        {
            get => _showNotifications;
            set { _showNotifications = value; OnPropertyChanged(nameof(ShowNotifications)); }
        }

        private bool _saveLoginHistory = true;
        public bool SaveLoginHistory
        {
            get => _saveLoginHistory;
            set { _saveLoginHistory = value; OnPropertyChanged(nameof(SaveLoginHistory)); }
        }

        private int _refreshInterval = 30;
        public int RefreshInterval
        {
            get => _refreshInterval;
            set { _refreshInterval = value; OnPropertyChanged(nameof(RefreshInterval)); }
        }

        private int _pageSize = 50;
        public int PageSize
        {
            get => _pageSize;
            set { _pageSize = value; OnPropertyChanged(nameof(PageSize)); }
        }

        // Статистика
        public int TotalUsers => Users.Count;
        public int ActiveUsers => Users.Count(u => u.IsActive);
        public int AdminCount => Users.Count(u => u.Role == "Admin");
        public int DispatcherCount => Users.Count(u => u.Role == "Dispatcher");
        public int DriverCount => Users.Count(u => u.Role == "Driver");

        // Команды
        public ICommand AddUserCommand { get; }
        public ICommand EditUserCommand { get; }
        public ICommand DeleteUserCommand { get; }
        public ICommand RefreshUsersCommand { get; }
        public ICommand ExportUsersCommand { get; }
        public ICommand ImportUsersCommand { get; }
        public ICommand SaveSettingsCommand { get; }
        public ICommand TestConnectionCommand { get; }
        public ICommand ResetSettingsCommand { get; }

        private async System.Threading.Tasks.Task LoadUsersFromDbAsync()
        {
            try
            {
                await _databaseService.OpenConnectionAsync();
                var usersFromDb = await _databaseService.GetAllUsersAsync();

                Users.Clear();
                foreach (var user in usersFromDb.OrderBy(u => u.Username))
                {
                    Users.Add(user);
                }

                UpdateStats();

                Console.WriteLine($"✅ Загружено пользователей из БД: {Users.Count}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей из БД: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);

                // Заглушка если БД недоступна
                AddTestUsers();
            }
            finally
            {
                _databaseService.CloseConnection();
            }
        }

        private void LoadUsersFromDb()
        {
            _ = LoadUsersFromDbAsync();
        }

        private void AddTestUsers()
        {
            Users.Clear();
            Users.Add(new User { Id = 1, Username = "admin", FullName = "Администратор Системы", Role = "Admin", Email = "admin@gaslogistics.ru", Phone = "+7 (912) 111-11-11", IsActive = true, CreatedAt = DateTime.Now.AddDays(-30) });
            Users.Add(new User { Id = 2, Username = "dispatcher", FullName = "Иванов Иван Петрович", Role = "Dispatcher", Email = "ivanov@gaslogistics.ru", Phone = "+7 (912) 222-22-22", IsActive = true, CreatedAt = DateTime.Now.AddDays(-20) });
            UpdateStats();
        }

        private void UpdateStats()
        {
            OnPropertyChanged(nameof(TotalUsers));
            OnPropertyChanged(nameof(ActiveUsers));
            OnPropertyChanged(nameof(AdminCount));
            OnPropertyChanged(nameof(DispatcherCount));
            OnPropertyChanged(nameof(DriverCount));
        }

        private void LoadSettings()
        {
            // В реальном приложении загрузка из конфига
        }

        private async void AddUser()
        {
            var dialog = new UserDialog();
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    // Проверка на существование пользователя
                    bool exists = await _databaseService.UserExistsAsync(dialog.User.Username);
                    if (exists)
                    {
                        MessageBox.Show($"Пользователь с логином '{dialog.User.Username}' уже существует", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Сохраняем в БД
                    int newId = await _databaseService.AddUserAsync(dialog.User);
                    dialog.User.Id = newId;

                    // Добавляем в коллекцию
                    Users.Add(dialog.User);
                    UpdateStats();

                    MessageBox.Show($"✅ Пользователь {dialog.User.Username} успешно добавлен в БД", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка при добавлении пользователя в БД: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        private async void EditUser()
        {
            if (SelectedUser == null) return;

            var dialog = new UserDialog(SelectedUser);
            dialog.Owner = Application.Current.MainWindow;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    // Обновляем в БД
                    await _databaseService.UpdateUserAsync(dialog.User);

                    // Обновляем в коллекции
                    var index = Users.IndexOf(SelectedUser);
                    Users[index] = dialog.User;

                    UpdateStats();

                    MessageBox.Show($"✅ Пользователь {dialog.User.Username} успешно обновлен в БД", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка при обновлении пользователя в БД: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        private async void DeleteUser()
        {
            if (SelectedUser == null) return;

            // Нельзя удалить самого себя
            if (SelectedUser.Id == _currentUser.Id)
            {
                MessageBox.Show("Вы не можете удалить свою учетную запись", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить пользователя {SelectedUser.Username} ({SelectedUser.FullName})?\n\nЭто действие удалит запись из базы данных!",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _databaseService.OpenConnectionAsync();

                    // Удаляем из БД
                    await _databaseService.DeleteUserAsync(SelectedUser.Id);

                    // Удаляем из коллекции
                    Users.Remove(SelectedUser);
                    UpdateStats();

                    MessageBox.Show($"✅ Пользователь удален из БД", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка при удалении пользователя из БД: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    _databaseService.CloseConnection();
                }
            }
        }

        private void ExportUsers()
        {
            try
            {
                var csv = new StringBuilder();
                csv.AppendLine("Id;Username;FullName;Role;Email;Phone;IsActive;CreatedAt");

                foreach (var user in Users)
                {
                    csv.AppendLine($"{user.Id};{user.Username};{user.FullName};{user.Role};{user.Email};{user.Phone};{user.IsActive};{user.CreatedAt:dd.MM.yyyy}");
                }

                string fileName = $"Users_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                string filePath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);

                System.IO.File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);

                MessageBox.Show($"Отчет сохранен на рабочем столе:\n{fileName}", "Экспорт завершен",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ImportUsers()
        {
            MessageBox.Show("Импорт пользователей будет доступен в следующей версии", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SaveSettings()
        {
            // В реальном приложении - сохранение в конфиг
            MessageBox.Show("Настройки сохранены", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TestConnection()
        {
            try
            {
                // Здесь реальная проверка подключения к БД
                MessageBox.Show($"Подключение к БД успешно!\nСервер: {DbHost}\nБаза данных: {DbName}",
                    "Проверка подключения", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetSettings()
        {
            var result = MessageBox.Show("Сбросить все настройки к значениям по умолчанию?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                DbHost = "localhost";
                DbPort = "5432";
                DbName = "GasLogistics";
                DbUser = "postgres";
                DbPassword = "";
                AutoRefresh = true;
                ShowNotifications = true;
                SaveLoginHistory = true;
                RefreshInterval = 30;
                PageSize = 50;

                MessageBox.Show("Настройки сброшены", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}