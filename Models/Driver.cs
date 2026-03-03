using System.ComponentModel;

namespace GasLogisticsSystem.Models
{
    public class Driver : INotifyPropertyChanged
    {
        private int _id;
        private string _fullName;
        private string _phone;
        private string _licenseCategory;
        private bool _isAvailable;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public int Id { get => _id; set { _id = value; OnPropertyChanged(nameof(Id)); } }
        public string FullName { get => _fullName; set { _fullName = value; OnPropertyChanged(nameof(FullName)); } }
        public string Phone { get => _phone; set { _phone = value; OnPropertyChanged(nameof(Phone)); } }
        public string LicenseCategory { get => _licenseCategory; set { _licenseCategory = value; OnPropertyChanged(nameof(LicenseCategory)); } }
        public bool IsAvailable { get => _isAvailable; set { _isAvailable = value; OnPropertyChanged(nameof(IsAvailable)); } }
    }
}