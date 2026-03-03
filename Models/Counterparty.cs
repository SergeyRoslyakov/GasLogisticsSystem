using System.ComponentModel;

namespace GasLogisticsSystem.Models
{
    public class Counterparty : INotifyPropertyChanged
    {
        private int _id;
        private string _name;
        private string _inn;
        private string _kpp;
        private string _type; 
        private string _phone;
        private string _email;
        private string _legalAddress;
        private decimal? _debt;
        private bool _isBlocked;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public int Id { get => _id; set { _id = value; OnPropertyChanged(nameof(Id)); } }
        public string Name { get => _name; set { _name = value; OnPropertyChanged(nameof(Name)); } }
        public string Inn { get => _inn; set { _inn = value; OnPropertyChanged(nameof(Inn)); } }
        public string Kpp { get => _kpp; set { _kpp = value; OnPropertyChanged(nameof(Kpp)); } }
        public string Type { get => _type; set { _type = value; OnPropertyChanged(nameof(Type)); } }
        public string Phone { get => _phone; set { _phone = value; OnPropertyChanged(nameof(Phone)); } }
        public string Email { get => _email; set { _email = value; OnPropertyChanged(nameof(Email)); } }
        public string LegalAddress { get => _legalAddress; set { _legalAddress = value; OnPropertyChanged(nameof(LegalAddress)); } }
        public decimal? Debt { get => _debt; set { _debt = value; OnPropertyChanged(nameof(Debt)); } }
        public bool IsBlocked { get => _isBlocked; set { _isBlocked = value; OnPropertyChanged(nameof(IsBlocked)); } }
    }
}