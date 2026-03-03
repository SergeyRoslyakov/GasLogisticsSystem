using System;
using System.Windows;
using GasLogisticsSystem.Services;

namespace GasLogisticsSystem.Views
{
    public partial class LoginWindow : Window
    {
        private AuthService _authService;

        // ИСПРАВЛЕНО: конструктор принимает AuthService, а не string
        public LoginWindow(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;

            // Для удобства тестирования
            UsernameBox.Text = "admin";
            PasswordBox.Password = "admin123";
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Введите имя пользователя и пароль");
                return;
            }

            try
            {
                var user = await _authService.LoginAsync(username, password);

                if (user != null)
                {
                    // ИСПРАВЛЕНО: передаем все необходимые параметры
                    // Вам нужно получить databaseService откуда-то
                    // Например, через свойство в App
                    var databaseService = (Application.Current as App)?.DatabaseService;

                    if (databaseService != null)
                    {
                        var mainWindow = new MainWindow(user, _authService, databaseService);
                        Application.Current.MainWindow = mainWindow;
                        mainWindow.Show();
                        this.Close();
                    }
                    else
                    {
                        ShowError("Ошибка инициализации сервисов");
                    }
                }
                else
                {
                    ShowError("Неверное имя пользователя или пароль");
                    PasswordBox.Password = "";
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка подключения: {ex.Message}");
            }
        }

        private void ShowError(string message)
        {
            ErrorMessageText.Text = message;
            ErrorMessageText.Visibility = Visibility.Visible;
        }

        // Добавьте этот метод если есть кнопка закрытия
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}