using System.ComponentModel;

namespace GasLogisticsSystem.Models
{
    public class Vehicle : INotifyPropertyChanged
    {
        private int _id;
        private string _licensePlate;
        private string _make;
        private string _model;
        private decimal _capacityTons;
        private decimal _capacityM3;
        private bool _isAvailable;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public int Id { get => _id; set { _id = value; OnPropertyChanged(nameof(Id)); } }
        public string LicensePlate { get => _licensePlate; set { _licensePlate = value; OnPropertyChanged(nameof(LicensePlate)); } }
        public string Make { get => _make; set { _make = value; OnPropertyChanged(nameof(Make)); } }
        public string Model { get => _model; set { _model = value; OnPropertyChanged(nameof(Model)); } }
        public decimal CapacityTons { get => _capacityTons; set { _capacityTons = value; OnPropertyChanged(nameof(CapacityTons)); } }
        public decimal CapacityM3 { get => _capacityM3; set { _capacityM3 = value; OnPropertyChanged(nameof(CapacityM3)); } }
        public bool IsAvailable { get => _isAvailable; set { _isAvailable = value; OnPropertyChanged(nameof(IsAvailable)); } }

        public string FullName => $"{Make} {Model} ({LicensePlate})";
    }
}