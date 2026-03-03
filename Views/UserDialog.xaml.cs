using System;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.Views
{
    public partial class UserDialog : Window
    {
        public User User { get; private set; }
        public ObservableCollection<string> Roles { get; set; }
        public string SelectedRole { get; set; }
        public bool IsNewUser { get; private set; }

        public UserDialog(User existingUser = null)
        {
            InitializeComponent();

            Roles = new ObservableCollection<string>
            {
                "Admin", "Dispatcher", "Logistician", "Driver", "Viewer"
            };

            if (existingUser != null)
            {
                User = existingUser;
                SelectedRole = User.Role;
                IsNewUser = false;

                // Очищаем поля пароля (не отображаем существующий)
                PasswordBox.Password = "";
                ConfirmPasswordBox.Password = "";
            }
            else
            {
                User = new User
                {
                    IsActive = true,
                    Role = "Viewer"
                };
                SelectedRole = "Viewer";
                IsNewUser = true;
            }

            DataContext = this;
        }

        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(User.Username))
            {
                MessageBox.Show("Имя пользователя обязательно", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(User.FullName))
            {
                MessageBox.Show("ФИО обязательно", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(SelectedRole))
            {
                MessageBox.Show("Роль обязательна", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка пароля для нового пользователя
            if (IsNewUser)
            {
                if (string.IsNullOrWhiteSpace(PasswordBox.Password))
                {
                    MessageBox.Show("Пароль обязателен для нового пользователя", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (PasswordBox.Password != ConfirmPasswordBox.Password)
                {
                    MessageBox.Show("Пароли не совпадают", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Хешируем пароль
                User.PasswordHash = HashPassword(PasswordBox.Password);
            }
            else
            {
                // Если пароль изменен
                if (!string.IsNullOrWhiteSpace(PasswordBox.Password))
                {
                    if (PasswordBox.Password != ConfirmPasswordBox.Password)
                    {
                        MessageBox.Show("Пароли не совпадают", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    User.PasswordHash = HashPassword(PasswordBox.Password);
                }
            }

            User.Role = SelectedRole;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}