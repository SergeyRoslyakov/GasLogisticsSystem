using GasLogisticsSystem.Models;
using GasLogisticsSystem.Services;
using GasLogisticsSystem.ViewModels;
using System.Windows;

namespace GasLogisticsSystem
{
    public partial class MainWindow : Window
    {
        public MainWindow(User user, AuthService authService, DatabaseService databaseService)  // Добавьте параметры
        {
            InitializeComponent();

            // ИСПРАВЛЕНО: передаем все необходимые параметры
            DataContext = new MainViewModel(databaseService, authService, user);
        }
    }
}