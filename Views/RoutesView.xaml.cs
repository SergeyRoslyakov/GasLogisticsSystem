using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GasLogisticsSystem.Views
{
    public partial class RoutesView : UserControl
    {
        public RoutesView()
        {
            InitializeComponent();
            this.Loaded += RoutesView_Loaded;
        }

        private void RoutesView_Loaded(object sender, RoutedEventArgs e)
        {
            Debug.WriteLine("=== RoutesView загружен ===");
        }

        private void RoutesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var viewModel = DataContext as ViewModels.RoutesViewModel;
            if (viewModel != null)
            {
                if (viewModel.SelectedRoute != null)
                {
                    Debug.WriteLine("=========================================");
                    Debug.WriteLine($"Выбран маршрут: ID={viewModel.SelectedRoute.Id}, {viewModel.SelectedRoute.Name}");
                    Debug.WriteLine($"Статус: {viewModel.SelectedRoute.Status}");

                    // Используем CurrentUser через свойство
                    Debug.WriteLine($"Водитель: {viewModel.CurrentUser?.IsDriver}");
                    Debug.WriteLine($"CanStartRoute: {viewModel.CanStartRoute}");
                    Debug.WriteLine($"CanCompleteRoute: {viewModel.CanCompleteRoute}");
                    Debug.WriteLine($"Прогресс: {viewModel.SelectedRoute.CompletedRequestsCount}/{viewModel.SelectedRoute.TotalRequestsCount}");
                    Debug.WriteLine("=========================================");

                    // Принудительно обновляем состояние команд
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        private void ShowRouteRequestsButton_Click(object sender, RoutedEventArgs e)
        {
            Debug.WriteLine("=== Нажата кнопка 'Заявки маршрута' ===");

            var viewModel = DataContext as ViewModels.RoutesViewModel;
            if (viewModel == null)
            {
                Debug.WriteLine("ViewModel не найден");
                return;
            }

            if (viewModel.SelectedRoute == null)
            {
                MessageBox.Show("Сначала выберите маршрут из списка",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Debug.WriteLine($"Открываем заявки для маршрута: {viewModel.SelectedRoute.Name}");

            // Вызываем команду для открытия окна с заявками
            viewModel.ShowRouteRequestsCommand?.Execute(null);
        }
    }
}