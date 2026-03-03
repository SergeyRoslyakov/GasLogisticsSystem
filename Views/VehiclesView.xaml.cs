using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace GasLogisticsSystem.Views
{
    public partial class VehiclesView : UserControl
    {
        public VehiclesView()
        {
            InitializeComponent();
            this.Loaded += VehiclesView_Loaded;
        }

        public void VehiclesView_Loaded(object sender, RoutedEventArgs e)
        {
            Debug.WriteLine("=== VehiclesView загружен ===");

            var viewModel = DataContext as ViewModels.VehiclesViewModel;
            if (viewModel != null)
            {
                Debug.WriteLine($"Коллекция Vehicles: {viewModel.Vehicles?.Count ?? 0}");
                Debug.WriteLine($"Отфильтрованная коллекция: {viewModel.FilteredVehicles?.Count ?? 0}");

                if (viewModel.FilteredVehicles != null && viewModel.FilteredVehicles.Count > 0)
                {
                    Debug.WriteLine("Первый элемент: " + viewModel.FilteredVehicles[0].LicensePlate);

                    // Принудительное обновление интерфейса
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        var dataGrid = this.FindName("VehiclesDataGrid") as DataGrid;
                        if (dataGrid != null)
                        {
                            dataGrid.Items.Refresh();
                            Debug.WriteLine("VehiclesDataGrid обновлен принудительно");
                        }
                    }), System.Windows.Threading.DispatcherPriority.Background);
                }
            }
        }
    }
}