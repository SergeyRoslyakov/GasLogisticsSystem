using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace GasLogisticsSystem.Models
{
    public class Route : INotifyPropertyChanged
    {
        private int _id;
        private DateTime _date;
        private int? _vehicleId;
        private int? _driverId;
        private string _name;
        private decimal _distanceKm;
        private string _status;
        private List<int> _requestIds;
        private string _pointsSequence;
        private DateTime _createdAt;
        private DateTime _updatedAt;

        // Для хранения выполненных заявок (загружается отдельно)
        private List<int> _completedRequestIds = new List<int>();

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        // Навигационные свойства
        public Vehicle Vehicle { get; set; }
        public Driver Driver { get; set; }
        public List<Request> Requests { get; set; } = new List<Request>();

        public int Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(nameof(Id)); }
        }

        public DateTime Date
        {
            get => _date;
            set { _date = value; OnPropertyChanged(nameof(Date)); }
        }

        public int? VehicleId
        {
            get => _vehicleId;
            set { _vehicleId = value; OnPropertyChanged(nameof(VehicleId)); }
        }

        public int? DriverId
        {
            get => _driverId;
            set { _driverId = value; OnPropertyChanged(nameof(DriverId)); }
        }

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(nameof(Name)); }
        }

        public decimal DistanceKm
        {
            get => _distanceKm;
            set { _distanceKm = value; OnPropertyChanged(nameof(DistanceKm)); }
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(nameof(Status)); }
        }

        public List<int> RequestIds
        {
            get => _requestIds ?? new List<int>();
            set
            {
                _requestIds = value;
                OnPropertyChanged(nameof(RequestIds));
                OnPropertyChanged(nameof(TotalRequestsCount));
            }
        }

        public string PointsSequence
        {
            get => _pointsSequence;
            set { _pointsSequence = value; OnPropertyChanged(nameof(PointsSequence)); }
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set { _createdAt = value; OnPropertyChanged(nameof(CreatedAt)); }
        }

        public DateTime UpdatedAt
        {
            get => _updatedAt;
            set { _updatedAt = value; OnPropertyChanged(nameof(UpdatedAt)); }
        }

        // Список выполненных заявок
        public List<int> CompletedRequestIds
        {
            get => _completedRequestIds;
            set
            {
                _completedRequestIds = value ?? new List<int>();
                OnPropertyChanged(nameof(CompletedRequestIds));
                OnPropertyChanged(nameof(CompletedRequestsCount));
                OnPropertyChanged(nameof(ProgressPercentage));
            }
        }

        // ВЫЧИСЛЯЕМЫЕ СВОЙСТВА (только для чтения)
        public int TotalRequestsCount => RequestIds?.Count ?? 0;

        public int CompletedRequestsCount => CompletedRequestIds?.Count ?? 0;

        public double ProgressPercentage
        {
            get
            {
                if (TotalRequestsCount == 0) return 0;
                return (double)CompletedRequestsCount / TotalRequestsCount * 100;
            }
        }

        // Отображение статуса на русском
        public string StatusDisplay
        {
            get
            {
                if (Status == "Formed") return "Сформирован";
                if (Status == "InProgress") return "В пути";
                if (Status == "Completed") return "Завершен";
                if (Status == "Cancelled") return "Отменен";
                return Status;
            }
        }

        // Цвет статуса
        public string StatusColor
        {
            get
            {
                if (Status == "Formed") return "#3498db"; // Синий
                if (Status == "InProgress") return "#f39c12"; // Оранжевый
                if (Status == "Completed") return "#2ecc71"; // Зеленый
                if (Status == "Cancelled") return "#e74c3c"; // Красный
                return "#95a5a6"; // Серый
            }
        }

        // Метод для обновления выполненных заявок
        public void UpdateCompletedRequests(List<Request> allRequests)
        {
            if (allRequests == null || RequestIds == null) return;

            CompletedRequestIds = allRequests
                .Where(r => RequestIds.Contains(r.Id) && r.Status == "Completed")
                .Select(r => r.Id)
                .ToList();
        }

        // Метод для проверки, все ли заявки выполнены
        public bool IsAllRequestsCompleted()
        {
            return TotalRequestsCount > 0 && CompletedRequestsCount == TotalRequestsCount;
        }

        // Метод для получения списка невыполненных заявок
        public List<int> GetPendingRequestIds()
        {
            if (RequestIds == null) return new List<int>();
            return RequestIds.Except(CompletedRequestIds).ToList();
        }
    }
}