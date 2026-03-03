using System;
using System.Windows;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.Views;

namespace GasLogisticsSystem
{
    public partial class App : Application
    {
        public DatabaseService DatabaseService { get; private set; }
        public AuthService AuthService { get; private set; }

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            try
            {
                string connectionString = "Host=localhost;Port=5432;Database=GasLogistics;Username=postgres;Password=1";

                DatabaseService = new DatabaseService(connectionString);
                AuthService = new AuthService(DatabaseService);

                var loginWindow = new LoginWindow(AuthService);
                loginWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при запуске приложения: {ex.Message}",
                               "Критическая ошибка",
                               MessageBoxButton.OK,
                               MessageBoxImage.Error);
                Shutdown();
            }
        }
    }
}