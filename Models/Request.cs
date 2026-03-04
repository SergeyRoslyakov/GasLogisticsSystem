using System;
using System.ComponentModel;

namespace GasLogisticsSystem.Models
{
    /// <summary>
    /// Модель заявки на поставку газа
    /// </summary>
    public class Request : INotifyPropertyChanged
    {
        private int _id;
        private int _counterpartyId;
        private DateTime _requestDate;
        private DateTime _desiredDeliveryDate;
        private decimal _requestedVolume;
        private decimal? _actualVolume;
        private string _deliveryAddress;
        private double _latitude;
        private double _longitude;
        private string _status;
        private string _notes;
        private bool _isUrgent;
        private bool _isSociallySignificant;

        public event PropertyChangedEventHandler PropertyChanged;

        private int? _assignedDriverId;

        public int? AssignedDriverId
        {
            get => _assignedDriverId;
            set { _assignedDriverId = value; OnPropertyChanged(nameof(AssignedDriverId)); }
        }
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public int Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(nameof(Id)); }
        }

        public int CounterpartyId
        {
            get => _counterpartyId;
            set { _counterpartyId = value; OnPropertyChanged(nameof(CounterpartyId)); }
        }

        private int _order;
        public int Order
        {
            get => _order;
            set { _order = value; OnPropertyChanged(nameof(Order)); }
        }
        public DateTime RequestDate
        {
            get => _requestDate;
            set { _requestDate = value; OnPropertyChanged(nameof(RequestDate)); }
        }

        public DateTime DesiredDeliveryDate
        {
            get => _desiredDeliveryDate;
            set { _desiredDeliveryDate = value; OnPropertyChanged(nameof(DesiredDeliveryDate)); }
        }

        public decimal RequestedVolume
        {
            get => _requestedVolume;
            set { _requestedVolume = value; OnPropertyChanged(nameof(RequestedVolume)); }
        }

        public decimal? ActualVolume
        {
            get => _actualVolume;
            set { _actualVolume = value; OnPropertyChanged(nameof(ActualVolume)); }
        }

        public string DeliveryAddress
        {
            get => _deliveryAddress;
            set { _deliveryAddress = value; OnPropertyChanged(nameof(DeliveryAddress)); }
        }

        public double Latitude
        {
            get => _latitude;
            set { _latitude = value; OnPropertyChanged(nameof(Latitude)); }
        }

        public double Longitude
        {
            get => _longitude;
            set { _longitude = value; OnPropertyChanged(nameof(Longitude)); }
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(nameof(Status)); }
        }

        public string Notes
        {
            get => _notes;
            set { _notes = value; OnPropertyChanged(nameof(Notes)); }
        }

        public bool IsUrgent
        {
            get => _isUrgent;
            set { _isUrgent = value; OnPropertyChanged(nameof(IsUrgent)); }
        }

        public bool IsSociallySignificant
        {
            get => _isSociallySignificant;
            set { _isSociallySignificant = value; OnPropertyChanged(nameof(IsSociallySignificant)); }
        }

        // Отображение статуса для интерфейса
        public string StatusDisplay
        {
            get
            {
                string status = Status;
                if (status == "New")
                    return "🆕 Новая";
                else if (status == "Confirmed")
                    return "✅ Подтверждена";
                else if (status == "UnderReview")
                    return "⏳ На рассмотрении";
                else if (status == "InRoute")
                    return "🚚 В маршруте";
                else if (status == "Completed")
                    return "✔ Выполнена";
                else if (status == "Cancelled")
                    return "❌ Отменена";
                else
                    return status;
            }
        }

        // Цвет статуса для индикации
        public string StatusColor
        {
            get
            {
                string status = Status;
                if (status == "New")
                    return "Blue";
                else if (status == "Confirmed")
                    return "Green";
                else if (status == "UnderReview")
                    return "Orange";
                else if (status == "InRoute")
                    return "Purple";
                else if (status == "Completed")
                    return "Gray";
                else if (status == "Cancelled")
                    return "Red";
                else
                    return "Black";
            }
        }
    }
}