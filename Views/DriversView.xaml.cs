using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace GasLogisticsSystem.Views
{
    public partial class DriversView : UserControl
    {
        public DriversView()
        {
            InitializeComponent();
            this.Loaded += DriversView_Loaded;
        }

        private void DriversView_Loaded(object sender, RoutedEventArgs e)
        {
            Debug.WriteLine("=== DriversView загружен ===");

            var viewModel = DataContext as ViewModels.DriversViewModel;
            if (viewModel != null)
            {
                Debug.WriteLine($"Коллекция Drivers: {viewModel.Drivers?.Count ?? 0}");
                Debug.WriteLine($"Отфильтрованная коллекция: {viewModel.FilteredDrivers?.Count ?? 0}");

                if (viewModel.FilteredDrivers != null && viewModel.FilteredDrivers.Count > 0)
                {
                    Debug.WriteLine("Первый элемент: " + viewModel.FilteredDrivers[0].FullName);

                    // Принудительное обновление интерфейса
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        var dataGrid = this.FindName("DriversDataGrid") as DataGrid;
                        if (dataGrid != null)
                        {
                            dataGrid.Items.Refresh();
                            Debug.WriteLine("DriversDataGrid обновлен принудительно");
                        }
                    }), System.Windows.Threading.DispatcherPriority.Background);
                }
            }
        }
    }
}