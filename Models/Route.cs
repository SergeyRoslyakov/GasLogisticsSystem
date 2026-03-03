using System;
using System.Collections.Generic;
using System.ComponentModel;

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

        // Навигационные свойства (не сохраняются в БД, заполняются отдельно)
        public Vehicle Vehicle { get; set; }
        public Driver Driver { get; set; }
        public List<Request> Requests { get; set; } = new List<Request>();

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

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
            set { _requestIds = value; OnPropertyChanged(nameof(RequestIds)); }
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
    }
}