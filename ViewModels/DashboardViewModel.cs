using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using GasLogisticsSystem.Models;

namespace GasLogisticsSystem.ViewModels
{
    public class DashboardViewModel : INotifyPropertyChanged
    {
        private readonly MainViewModel _mainViewModel;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public DashboardViewModel(MainViewModel mainViewModel)
        {
            _mainViewModel = mainViewModel;
            UpdateData();
        }

        public void UpdateData()
        {
            OnPropertyChanged(nameof(TotalRequests));
            OnPropertyChanged(nameof(ActiveRequests));
            OnPropertyChanged(nameof(TotalRoutes));
            OnPropertyChanged(nameof(AvailableVehicles));
            OnPropertyChanged(nameof(AvailableDrivers));
            OnPropertyChanged(nameof(TotalCounterparties));
            OnPropertyChanged(nameof(DebtorsCount));
            OnPropertyChanged(nameof(TotalDebt));

            // Статусы заявок
            OnPropertyChanged(nameof(NewRequestsCount));
            OnPropertyChanged(nameof(ConfirmedRequestsCount));
            OnPropertyChanged(nameof(InRouteRequestsCount));
            OnPropertyChanged(nameof(CompletedRequestsCount));
            OnPropertyChanged(nameof(CancelledRequestsCount));

            // Проценты
            OnPropertyChanged(nameof(NewRequestsPercent));
            OnPropertyChanged(nameof(ConfirmedRequestsPercent));
            OnPropertyChanged(nameof(InRouteRequestsPercent));
            OnPropertyChanged(nameof(CompletedRequestsPercent));
            OnPropertyChanged(nameof(CancelledRequestsPercent));

            OnPropertyChanged(nameof(RecentRequests));
            OnPropertyChanged(nameof(ActiveRoutes));
        }

        // Общее количество
        public int TotalRequests => _mainViewModel.Requests.Count;
        public int ActiveRequests => _mainViewModel.Requests.Count(r => r.Status == "New" || r.Status == "Confirmed" || r.Status == "InRoute");
        public int TotalRoutes => _mainViewModel.Routes.Count;
        public int AvailableVehicles => _mainViewModel.Vehicles.Count(v => v.IsAvailable);
        public int AvailableDrivers => _mainViewModel.Drivers.Count(d => d.IsAvailable);
        public int TotalCounterparties => _mainViewModel.Counterparties.Count;

        // Должники
        public int DebtorsCount => _mainViewModel.Counterparties.Count(c => c.Debt > 0);
        public decimal TotalDebt => _mainViewModel.Counterparties.Where(c => c.Debt.HasValue).Sum(c => c.Debt.Value);

        // Статусы заявок
        public int NewRequestsCount => _mainViewModel.Requests.Count(r => r.Status == "New");
        public int ConfirmedRequestsCount => _mainViewModel.Requests.Count(r => r.Status == "Confirmed");
        public int InRouteRequestsCount => _mainViewModel.Requests.Count(r => r.Status == "InRoute");
        public int CompletedRequestsCount => _mainViewModel.Requests.Count(r => r.Status == "Completed");
        public int CancelledRequestsCount => _mainViewModel.Requests.Count(r => r.Status == "Cancelled");

        // Проценты
        public double NewRequestsPercent => TotalRequests == 0 ? 0 : (double)NewRequestsCount / TotalRequests * 100;
        public double ConfirmedRequestsPercent => TotalRequests == 0 ? 0 : (double)ConfirmedRequestsCount / TotalRequests * 100;
        public double InRouteRequestsPercent => TotalRequests == 0 ? 0 : (double)InRouteRequestsCount / TotalRequests * 100;
        public double CompletedRequestsPercent => TotalRequests == 0 ? 0 : (double)CompletedRequestsCount / TotalRequests * 100;
        public double CancelledRequestsPercent => TotalRequests == 0 ? 0 : (double)CancelledRequestsCount / TotalRequests * 100;

        // Последние заявки
        public ObservableCollection<Request> RecentRequests =>
            new ObservableCollection<Request>(_mainViewModel.Requests.OrderByDescending(r => r.RequestDate).Take(5));

        // Активные маршруты
        public ObservableCollection<Route> ActiveRoutes =>
            new ObservableCollection<Route>(_mainViewModel.Routes.Where(r => r.Status == "InProgress" || r.Status == "Formed"));
    }
}