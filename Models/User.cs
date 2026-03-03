using System;
using System.ComponentModel;

namespace GasLogisticsSystem.Models
{
    public class User : INotifyPropertyChanged
    {
        private int _id;
        private string _username;
        private string _passwordHash;
        private string _fullName;
        private string _role;
        private string _email;
        private string _phone;
        private bool _isActive;
        private DateTime _lastLogin;
        private DateTime _createdAt;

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

        public string Username
        {
            get => _username;
            set { _username = value; OnPropertyChanged(nameof(Username)); }
        }

        public string PasswordHash
        {
            get => _passwordHash;
            set { _passwordHash = value; OnPropertyChanged(nameof(PasswordHash)); }
        }

        public string FullName
        {
            get => _fullName;
            set { _fullName = value; OnPropertyChanged(nameof(FullName)); }
        }

        public string Role
        {
            get => _role;
            set { _role = value; OnPropertyChanged(nameof(Role)); }
        }

        public string Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(nameof(Email)); }
        }

        public string Phone
        {
            get => _phone;
            set { _phone = value; OnPropertyChanged(nameof(Phone)); }
        }

        public bool IsActive
        {
            get => _isActive;
            set { _isActive = value; OnPropertyChanged(nameof(IsActive)); }
        }

        public DateTime LastLogin
        {
            get => _lastLogin;
            set { _lastLogin = value; OnPropertyChanged(nameof(LastLogin)); }
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set { _createdAt = value; OnPropertyChanged(nameof(CreatedAt)); }
        }

        // Отображение роли на русском
        public string RoleDisplay
        {
            get
            {
                if (Role == "Admin")
                    return "Администратор";
                else if (Role == "Dispatcher")
                    return "Диспетчер";
                else if (Role == "Logistician")
                    return "Логист";
                else if (Role == "Driver")
                    return "Водитель";
                else if (Role == "Viewer")
                    return "Наблюдатель";
                else
                    return Role;
            }
        }

        // ================ ПРАВА ДОСТУПА ================

        // Заявки
        public bool CanViewRequests => Role == "Admin" || Role == "Dispatcher" || Role == "Logistician" || Role == "Viewer" || Role == "Driver";
        public bool CanEditRequests => Role == "Admin" || Role == "Dispatcher";
        public bool CanDeleteRequests => Role == "Admin";

        // Маршруты
        public bool CanViewRoutes => Role == "Admin" || Role == "Dispatcher" || Role == "Logistician" || Role == "Driver" || Role == "Viewer";
        public bool CanCreateRoutes => Role == "Admin" || Role == "Logistician";
        public bool CanEditRoutes => Role == "Admin" || Role == "Logistician";
        public bool CanDeleteRoutes => Role == "Admin";
        public bool CanOptimizeRoutes => Role == "Admin" || Role == "Logistician";

        // Контрагенты - ИСПРАВЛЕНО: теперь все видят, кроме водителя
        public bool CanViewCounterparties => Role == "Admin" || Role == "Dispatcher" || Role == "Logistician" || Role == "Viewer";
        public bool CanEditCounterparties => Role == "Admin";

        // Транспорт - ИСПРАВЛЕНО: теперь все видят, кроме диспетчера
        public bool CanViewVehicles => Role == "Admin" || Role == "Logistician" || Role == "Driver" || Role == "Viewer";
        public bool CanEditVehicles => Role == "Admin";

        // Водители - ИСПРАВЛЕНО: теперь все видят, кроме диспетчера
        public bool CanViewDrivers => Role == "Admin" || Role == "Logistician" || Role == "Driver" || Role == "Viewer";
        public bool CanEditDrivers => Role == "Admin";

        // Настройки
        public bool CanViewSettings => Role == "Admin";
        public bool CanManageUsers => Role == "Admin";

        // Для водителя
        public bool IsDriver => Role == "Driver";
    }
}