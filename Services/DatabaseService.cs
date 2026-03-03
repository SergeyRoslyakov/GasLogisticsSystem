using GasLogisticsSystem.Models;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading.Tasks;

namespace GasLogisticsSystem.Services
{
    /// <summary>
    /// Сервис для работы с базой данных PostgreSQL
    /// </summary>
    public class DatabaseService : IDisposable
    {
        private readonly string _connectionString;
        private NpgsqlConnection _connection;
        private readonly object _lockObject = new object();

        public DatabaseService(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Открыть соединение с базой данных
        /// </summary>
        public async Task OpenConnectionAsync()
        {
            await GetConnectionAsync();
        }
        public async Task<NpgsqlConnection> GetConnectionAsync()
        {
            if (_connection == null)
            {
                _connection = new NpgsqlConnection(_connectionString);
            }

            if (_connection.State != ConnectionState.Open)
            {
                await _connection.OpenAsync();
                Console.WriteLine("✅ Подключение к PostgreSQL открыто");
            }

            return _connection;
        }

        /// <summary>
        /// Закрыть соединение с базой данных
        /// </summary>
        public void CloseConnection()
        {
            if (_connection != null && _connection.State == ConnectionState.Open)
            {
                _connection.Close();
                Console.WriteLine("✅ Соединение с PostgreSQL закрыто");
            }
        }

        public void Dispose()
        {
            CloseConnection();
            _connection?.Dispose();
        }

        #region Заявки (Requests)

        /// <summary>
        /// Получить все заявки
        /// </summary>
        public async Task<List<Request>> GetAllRequestsAsync()
        {
            var requests = new List<Request>();
            NpgsqlConnection connection = null;

            try
            {
                connection = await GetConnectionAsync();

                string sql = "SELECT * FROM public.\"Requests\" ORDER BY \"RequestDate\" DESC";
                Console.WriteLine($"Выполняется SQL: {sql}");

                using (var cmd = new NpgsqlCommand(sql, connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        requests.Add(MapRequestFromReader(reader));
                    }
                }

                Console.WriteLine($"Загружено заявок: {requests.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки заявок: {ex.Message}");
                throw;
            }

            return requests;
        }

        /// <summary>
        /// Получить заявки по статусу
        /// </summary>
        public async Task<List<Request>> GetRequestsByStatusAsync(string status)
        {
            var requests = new List<Request>();

            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Requests\" WHERE \"Status\" = @status ORDER BY \"RequestDate\" DESC";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("status", status);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            requests.Add(MapRequestFromReader(reader));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки заявок по статусу: {ex.Message}");
                throw;
            }

            return requests;
        }

        /// <summary>
        /// Получить заявки для планирования (статус "Confirmed")
        /// </summary>
        public async Task<List<Request>> GetRequestsForPlanningAsync()
        {
            return await GetRequestsByStatusAsync("Confirmed");
        }

        /// <summary>
        /// Добавить новую заявку
        /// </summary>
        public async Task<int> AddRequestAsync(Request request)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"INSERT INTO public.""Requests"" 
                    (""CounterpartyId"", ""RequestDate"", ""DesiredDeliveryDate"", ""RequestedVolume"", 
                     ""DeliveryAddress"", ""Latitude"", ""Longitude"", ""Status"", ""Notes"", 
                     ""IsUrgent"", ""IsSociallySignificant"")
                    VALUES
                    (@counterpartyId, @requestDate, @desiredDate, @volume,
                     @address, @latitude, @longitude, @status, @notes,
                     @isUrgent, @isSociallySignificant)
                    RETURNING ""Id"";";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("counterpartyId", request.CounterpartyId);
                    cmd.Parameters.AddWithValue("requestDate", request.RequestDate);
                    cmd.Parameters.AddWithValue("desiredDate", request.DesiredDeliveryDate);
                    cmd.Parameters.AddWithValue("volume", request.RequestedVolume);
                    cmd.Parameters.AddWithValue("address", request.DeliveryAddress);
                    cmd.Parameters.AddWithValue("latitude", request.Latitude);
                    cmd.Parameters.AddWithValue("longitude", request.Longitude);
                    cmd.Parameters.AddWithValue("status", request.Status ?? "New");
                    cmd.Parameters.AddWithValue("notes", request.Notes ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("isUrgent", request.IsUrgent);
                    cmd.Parameters.AddWithValue("isSociallySignificant", request.IsSociallySignificant);

                    var result = await cmd.ExecuteScalarAsync();
                    int newId = Convert.ToInt32(result);
                    Console.WriteLine($"Добавлена заявка с ID: {newId}");
                    return newId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления заявки: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Обновить заявку
        /// </summary>
        public async Task UpdateRequestAsync(Request request)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"UPDATE public.""Requests"" SET
                    ""CounterpartyId"" = @counterpartyId,
                    ""RequestDate"" = @requestDate,
                    ""DesiredDeliveryDate"" = @desiredDate,
                    ""RequestedVolume"" = @volume,
                    ""ActualVolume"" = @actualVolume,
                    ""DeliveryAddress"" = @address,
                    ""Latitude"" = @latitude,
                    ""Longitude"" = @longitude,
                    ""Status"" = @status,
                    ""Notes"" = @notes,
                    ""IsUrgent"" = @isUrgent,
                    ""IsSociallySignificant"" = @isSociallySignificant
                    WHERE ""Id"" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", request.Id);
                    cmd.Parameters.AddWithValue("counterpartyId", request.CounterpartyId);
                    cmd.Parameters.AddWithValue("requestDate", request.RequestDate);
                    cmd.Parameters.AddWithValue("desiredDate", request.DesiredDeliveryDate);
                    cmd.Parameters.AddWithValue("volume", request.RequestedVolume);
                    cmd.Parameters.AddWithValue("actualVolume", request.ActualVolume ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("address", request.DeliveryAddress);
                    cmd.Parameters.AddWithValue("latitude", request.Latitude);
                    cmd.Parameters.AddWithValue("longitude", request.Longitude);
                    cmd.Parameters.AddWithValue("status", request.Status);
                    cmd.Parameters.AddWithValue("notes", request.Notes ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("isUrgent", request.IsUrgent);
                    cmd.Parameters.AddWithValue("isSociallySignificant", request.IsSociallySignificant);

                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"Обновлена заявка с ID: {request.Id}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновления заявки: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Обновить статус заявки
        /// </summary>
        public async Task UpdateRequestStatusAsync(int id, string status)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "UPDATE public.\"Requests\" SET \"Status\" = @status WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    cmd.Parameters.AddWithValue("status", status);
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"Обновлен статус заявки {id}: {status}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновления статуса: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Удалить заявку
        /// </summary>
        public async Task DeleteRequestAsync(int id)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "DELETE FROM public.\"Requests\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"Удалена заявка с ID: {id}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка удаления заявки: {ex.Message}");
                throw;
            }
        }

        #endregion

        #region Контрагенты (Counterparties)

        /// <summary>
        /// Получить всех контрагентов
        /// </summary>
        public async Task<List<Counterparty>> GetAllCounterpartiesAsync()
        {
            var counterparties = new List<Counterparty>();

            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Counterparties\" ORDER BY \"Name\"";
                Console.WriteLine($"Выполняется SQL: {sql}");

                using (var cmd = new NpgsqlCommand(sql, _connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        counterparties.Add(MapCounterpartyFromReader(reader));
                    }
                }

                Console.WriteLine($"Загружено контрагентов: {counterparties.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки контрагентов: {ex.Message}");
                throw;
            }

            return counterparties;
        }

        /// <summary>
        /// Проверить возможность поставки контрагенту (отсутствие блокировки)
        /// </summary>
        public async Task<bool> CanSupplyToCounterpartyAsync(int counterpartyId)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT \"IsBlocked\" FROM public.\"Counterparties\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", counterpartyId);
                    var result = await cmd.ExecuteScalarAsync();
                    return result != null && !(bool)result;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка проверки контрагента: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Добавить нового контрагента
        /// </summary>
        public async Task<int> AddCounterpartyAsync(Counterparty counterparty)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"INSERT INTO public.""Counterparties"" 
                    (""Name"", ""Inn"", ""Kpp"", ""Type"", ""Phone"", ""Email"", ""LegalAddress"", ""Debt"", ""IsBlocked"")
                    VALUES
                    (@name, @inn, @kpp, @type, @phone, @email, @address, @debt, @isBlocked)
                    RETURNING ""Id"";";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("name", counterparty.Name);
                    cmd.Parameters.AddWithValue("inn", counterparty.Inn);
                    cmd.Parameters.AddWithValue("kpp", counterparty.Kpp ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("type", counterparty.Type);
                    cmd.Parameters.AddWithValue("phone", counterparty.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("email", counterparty.Email ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("address", counterparty.LegalAddress);
                    cmd.Parameters.AddWithValue("debt", counterparty.Debt ?? 0);
                    cmd.Parameters.AddWithValue("isBlocked", counterparty.IsBlocked);

                    var result = await cmd.ExecuteScalarAsync();
                    int newId = Convert.ToInt32(result);
                    Console.WriteLine($"Добавлен контрагент с ID: {newId}");
                    return newId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления контрагента: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Обновить контрагента
        /// </summary>
        public async Task UpdateCounterpartyAsync(Counterparty counterparty)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"UPDATE public.""Counterparties"" SET
            ""Name"" = @name,
            ""Inn"" = @inn,
            ""Kpp"" = @kpp,
            ""Type"" = @type,
            ""Phone"" = @phone,
            ""Email"" = @email,
            ""LegalAddress"" = @address,
            ""Debt"" = @debt,
            ""IsBlocked"" = @isBlocked
            WHERE ""Id"" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", counterparty.Id);
                    cmd.Parameters.AddWithValue("name", counterparty.Name);
                    cmd.Parameters.AddWithValue("inn", counterparty.Inn);
                    cmd.Parameters.AddWithValue("kpp", counterparty.Kpp ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("type", counterparty.Type);
                    cmd.Parameters.AddWithValue("phone", counterparty.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("email", counterparty.Email ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("address", counterparty.LegalAddress);
                    cmd.Parameters.AddWithValue("debt", counterparty.Debt ?? 0);
                    cmd.Parameters.AddWithValue("isBlocked", counterparty.IsBlocked);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Контрагент ID {counterparty.Id} обновлен в БД. Строк изменено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка обновления контрагента в БД: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Удалить контрагента
        /// </summary>
        public async Task DeleteCounterpartyAsync(int id)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "DELETE FROM public.\"Counterparties\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Контрагент ID {id} удален из БД. Строк удалено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка удаления контрагента из БД: {ex.Message}");
                throw;
            }
        }

        #endregion

        #region Транспортные средства (Vehicles)

        /// <summary>
        /// Получить все транспортные средства
        /// </summary>
        public async Task<List<Vehicle>> GetAllVehiclesAsync()
        {
            var vehicles = new List<Vehicle>();

            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Vehicles\" ORDER BY \"LicensePlate\"";
                Console.WriteLine($"Выполняется SQL: {sql}");

                using (var cmd = new NpgsqlCommand(sql, _connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        vehicles.Add(MapVehicleFromReader(reader));
                    }
                }

                Console.WriteLine($"Загружено транспорта: {vehicles.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки транспорта: {ex.Message}");
                throw;
            }

            return vehicles;
        }

        /// <summary>
        /// Получить доступные транспортные средства
        /// </summary>
        public async Task<List<Vehicle>> GetAvailableVehiclesAsync()
        {
            var vehicles = new List<Vehicle>();

            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Vehicles\" WHERE \"IsAvailable\" = true ORDER BY \"LicensePlate\"";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        vehicles.Add(MapVehicleFromReader(reader));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки доступного транспорта: {ex.Message}");
                throw;
            }

            return vehicles;
        }

        /// <summary>
        /// Добавить новое транспортное средство
        /// </summary>
        public async Task<int> AddVehicleAsync(Vehicle vehicle)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"INSERT INTO public.""Vehicles"" 
                    (""LicensePlate"", ""Make"", ""Model"", ""CapacityTons"", ""CapacityM3"", ""IsAvailable"")
                    VALUES
                    (@licensePlate, @make, @model, @capacityTons, @capacityM3, @isAvailable)
                    RETURNING ""Id"";";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("licensePlate", vehicle.LicensePlate);
                    cmd.Parameters.AddWithValue("make", vehicle.Make);
                    cmd.Parameters.AddWithValue("model", vehicle.Model);
                    cmd.Parameters.AddWithValue("capacityTons", vehicle.CapacityTons);
                    cmd.Parameters.AddWithValue("capacityM3", vehicle.CapacityM3);
                    cmd.Parameters.AddWithValue("isAvailable", vehicle.IsAvailable);

                    var result = await cmd.ExecuteScalarAsync();
                    int newId = Convert.ToInt32(result);
                    Console.WriteLine($"Добавлен транспорт с ID: {newId}");
                    return newId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления транспорта: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Обновить транспортное средство
        /// </summary>
        public async Task UpdateVehicleAsync(Vehicle vehicle)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"UPDATE public.""Vehicles"" SET
            ""LicensePlate"" = @licensePlate,
            ""Make"" = @make,
            ""Model"" = @model,
            ""CapacityTons"" = @capacityTons,
            ""CapacityM3"" = @capacityM3,
            ""IsAvailable"" = @isAvailable
            WHERE ""Id"" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", vehicle.Id);
                    cmd.Parameters.AddWithValue("licensePlate", vehicle.LicensePlate);
                    cmd.Parameters.AddWithValue("make", vehicle.Make);
                    cmd.Parameters.AddWithValue("model", vehicle.Model);
                    cmd.Parameters.AddWithValue("capacityTons", vehicle.CapacityTons);
                    cmd.Parameters.AddWithValue("capacityM3", vehicle.CapacityM3);
                    cmd.Parameters.AddWithValue("isAvailable", vehicle.IsAvailable);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Транспорт ID {vehicle.Id} обновлен в БД. Строк изменено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка обновления транспорта в БД: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Удалить транспортное средство
        /// </summary>
        public async Task DeleteVehicleAsync(int id)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "DELETE FROM public.\"Vehicles\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Транспорт ID {id} удален из БД. Строк удалено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка удаления транспорта из БД: {ex.Message}");
                throw;
            }
        }


        #endregion

        #region Водители (Drivers)

        /// <summary>
        /// Получить всех водителей
        /// </summary>
        public async Task<List<Driver>> GetAllDriversAsync()
        {
            var drivers = new List<Driver>();

            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Drivers\" ORDER BY \"FullName\"";
                Console.WriteLine($"Выполняется SQL: {sql}");

                using (var cmd = new NpgsqlCommand(sql, _connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        drivers.Add(MapDriverFromReader(reader));
                    }
                }

                Console.WriteLine($"Загружено водителей: {drivers.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки водителей: {ex.Message}");
                throw;
            }

            return drivers;
        }

        /// <summary>
        /// Получить доступных водителей
        /// </summary>
        public async Task<List<Driver>> GetAvailableDriversAsync()
        {
            var drivers = new List<Driver>();

            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Drivers\" WHERE \"IsAvailable\" = true ORDER BY \"FullName\"";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        drivers.Add(MapDriverFromReader(reader));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки доступных водителей: {ex.Message}");
                throw;
            }

            return drivers;
        }

        /// <summary>
        /// Добавить нового водителя
        /// </summary>
        public async Task<int> AddDriverAsync(Driver driver)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"INSERT INTO public.""Drivers"" 
                    (""FullName"", ""Phone"", ""LicenseCategory"", ""IsAvailable"")
                    VALUES
                    (@fullName, @phone, @licenseCategory, @isAvailable)
                    RETURNING ""Id"";";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("fullName", driver.FullName);
                    cmd.Parameters.AddWithValue("phone", driver.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("licenseCategory", driver.LicenseCategory);
                    cmd.Parameters.AddWithValue("isAvailable", driver.IsAvailable);

                    var result = await cmd.ExecuteScalarAsync();
                    int newId = Convert.ToInt32(result);
                    Console.WriteLine($"Добавлен водитель с ID: {newId}");
                    return newId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления водителя: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Обновить водителя
        /// </summary>
        public async Task UpdateDriverAsync(Driver driver)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"UPDATE public.""Drivers"" SET
            ""FullName"" = @fullName,
            ""Phone"" = @phone,
            ""LicenseCategory"" = @licenseCategory,
            ""IsAvailable"" = @isAvailable
            WHERE ""Id"" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", driver.Id);
                    cmd.Parameters.AddWithValue("fullName", driver.FullName);
                    cmd.Parameters.AddWithValue("phone", driver.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("licenseCategory", driver.LicenseCategory);
                    cmd.Parameters.AddWithValue("isAvailable", driver.IsAvailable);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Водитель ID {driver.Id} обновлен в БД. Строк изменено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка обновления водителя в БД: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Удалить водителя
        /// </summary>
        public async Task DeleteDriverAsync(int id)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "DELETE FROM public.\"Drivers\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Водитель ID {id} удален из БД. Строк удалено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка удаления водителя из БД: {ex.Message}");
                throw;
            }
        }

        #endregion

        #region Маршруты (Routes)

        /// <summary>
        /// Получить все маршруты
        /// </summary>
        public async Task<List<Route>> GetAllRoutesAsync()
        {
            var routes = new List<Route>();

            try
            {
                var connection = await GetConnectionAsync();
                string sql = "SELECT * FROM public.\"Routes\" ORDER BY \"Date\" DESC";
                Console.WriteLine($"📊 Выполняется SQL: {sql}");

                using (var cmd = new NpgsqlCommand(sql, connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var route = MapRouteFromReader(reader);
                        routes.Add(route);
                        Console.WriteLine($"  📍 Маршрут ID: {route.Id}, Название: {route.Name}, Дата: {route.Date:dd.MM.yyyy}");
                    }
                }

                Console.WriteLine($"✅ Загружено маршрутов из БД: {routes.Count}");

                if (routes.Count == 0)
                {
                    Console.WriteLine("⚠️ В таблице Routes нет данных!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки маршрутов: {ex.Message}");
                throw;
            }

            return routes;
        }
        public async Task<Route> GetRouteByIdAsync(int id)
        {
            try
            {
                var connection = await GetConnectionAsync();
                string sql = "SELECT * FROM public.\"Routes\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("id", id);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapRouteFromReader(reader);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки маршрута: {ex.Message}");
                throw;
            }

            return null;
        }
        /// <summary>
        /// Добавить маршрут в БД
        /// </summary>
        public async Task<int> AddRouteAsync(Route route)
        {
            try
            {
                var connection = await GetConnectionAsync();

                string sql = @"INSERT INTO public.""Routes"" 
            (""Date"", ""VehicleId"", ""DriverId"", ""Name"", ""DistanceKm"", ""Status"", ""RequestIds"", ""PointsSequence"")
            VALUES
            (@date, @vehicleId, @driverId, @name, @distance, @status, @requestIds::jsonb, @pointsSequence::jsonb)
            RETURNING ""Id"";";

                using (var cmd = new NpgsqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("date", route.Date);
                    cmd.Parameters.AddWithValue("vehicleId", route.VehicleId ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("driverId", route.DriverId ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("name", route.Name);
                    cmd.Parameters.AddWithValue("distance", route.DistanceKm);
                    cmd.Parameters.AddWithValue("status", route.Status ?? "Formed");

                    // Убеждаемся, что RequestIds не null
                    var requestIds = route.RequestIds ?? new List<int>();
                    cmd.Parameters.AddWithValue("requestIds", JsonSerializer.Serialize(requestIds));

                    // Убеждаемся, что PointsSequence не null и правильно форматирован
                    string pointsSequence = string.IsNullOrEmpty(route.PointsSequence) ? "[]" : route.PointsSequence;
                    cmd.Parameters.AddWithValue("pointsSequence", pointsSequence);

                    var result = await cmd.ExecuteScalarAsync();
                    int newId = Convert.ToInt32(result);
                    Console.WriteLine($"✅ Маршрут добавлен в БД с ID: {newId}");
                    return newId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка добавления маршрута в БД: {ex.Message}");
                throw;
            }
        }
        /// <summary>
        /// Обновить маршрут в БД
        /// </summary>
        public async Task UpdateRouteAsync(Route route)
        {
            try
            {
                var connection = await GetConnectionAsync();

                string sql = @"UPDATE public.""Routes"" SET
            ""Date"" = @date,
            ""VehicleId"" = @vehicleId,
            ""DriverId"" = @driverId,
            ""Name"" = @name,
            ""DistanceKm"" = @distance,
            ""Status"" = @status,
            ""RequestIds"" = @requestIds::jsonb,
            ""PointsSequence"" = @pointsSequence::jsonb
            WHERE ""Id"" = @id";

                using (var cmd = new NpgsqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("id", route.Id);
                    cmd.Parameters.AddWithValue("date", route.Date);
                    cmd.Parameters.AddWithValue("vehicleId", route.VehicleId ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("driverId", route.DriverId ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("name", route.Name);
                    cmd.Parameters.AddWithValue("distance", route.DistanceKm);
                    cmd.Parameters.AddWithValue("status", route.Status);

                    var requestIds = route.RequestIds ?? new List<int>();
                    cmd.Parameters.AddWithValue("requestIds", JsonSerializer.Serialize(requestIds));

                    string pointsSequence = string.IsNullOrEmpty(route.PointsSequence) ? "[]" : route.PointsSequence;
                    cmd.Parameters.AddWithValue("pointsSequence", pointsSequence);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Маршрут ID {route.Id} обновлен в БД. Строк изменено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка обновления маршрута в БД: {ex.Message}");
                throw;
            }
        }

        public async Task DeleteRouteAsync(int id)
        {
            try
            {
                var connection = await GetConnectionAsync();

                string sql = "DELETE FROM public.\"Routes\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Маршрут ID {id} удален из БД. Строк удалено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка удаления маршрута из БД: {ex.Message}");
                throw;
            }
        }
        public async Task<List<Route>> GetRoutesByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            var routes = new List<Route>();

            try
            {
                var connection = await GetConnectionAsync();
                string sql = "SELECT * FROM public.\"Routes\" WHERE \"Date\" BETWEEN @startDate AND @endDate ORDER BY \"Date\" DESC";

                using (var cmd = new NpgsqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("startDate", startDate);
                    cmd.Parameters.AddWithValue("endDate", endDate);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            routes.Add(MapRouteFromReader(reader));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки маршрутов по дате: {ex.Message}");
                throw;
            }

            return routes;
        }
        public async Task<List<Route>> GetActiveRoutesAsync()
        {
            var routes = new List<Route>();

            try
            {
                var connection = await GetConnectionAsync();
                string sql = "SELECT * FROM public.\"Routes\" WHERE \"Status\" IN ('Formed', 'InProgress') ORDER BY \"Date\" DESC";

                using (var cmd = new NpgsqlCommand(sql, connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        routes.Add(MapRouteFromReader(reader));
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка загрузки активных маршрутов: {ex.Message}");
                throw;
            }

            return routes;
        }
        /// <summary>
        /// Сохранить маршрут (добавить или обновить)
        /// </summary>
        public async Task<int> SaveRouteAsync(Route route)
        {
            if (route.Id == 0)
            {
                return await InsertRouteAsync(route);
            }
            else
            {
                await UpdateRouteAsync(route);
                return route.Id;
            }
        }

        private async Task<int> InsertRouteAsync(Route route)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"INSERT INTO public.""Routes"" 
                    (""Date"", ""VehicleId"", ""DriverId"", ""Name"", 
                     ""DistanceKm"", ""Status"", ""RequestIds"", ""PointsSequence"")
                    VALUES
                    (@date, @vehicleId, @driverId, @name,
                     @distance, @status, @requestIds::jsonb, @pointsSequence)
                    RETURNING ""Id"";";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("date", route.Date);
                    cmd.Parameters.AddWithValue("vehicleId", route.VehicleId ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("driverId", route.DriverId ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("name", route.Name);
                    cmd.Parameters.AddWithValue("distance", route.DistanceKm);
                    cmd.Parameters.AddWithValue("status", route.Status ?? "Formed");
                    cmd.Parameters.AddWithValue("requestIds", JsonSerializer.Serialize(route.RequestIds ?? new List<int>()));
                    cmd.Parameters.AddWithValue("pointsSequence", route.PointsSequence ?? "[]");

                    var result = await cmd.ExecuteScalarAsync();
                    int newId = Convert.ToInt32(result);
                    Console.WriteLine($"Добавлен маршрут с ID: {newId}");
                    return newId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления маршрута: {ex.Message}");
                throw;
            }
        }

        #endregion

        #region Методы отображения (Mapping Methods)

        private Request MapRequestFromReader(NpgsqlDataReader reader)
        {
            var request = new Request();
            request.Id = Convert.ToInt32(reader["Id"]);
            request.CounterpartyId = Convert.ToInt32(reader["CounterpartyId"]);
            request.RequestDate = Convert.ToDateTime(reader["RequestDate"]);
            request.DesiredDeliveryDate = Convert.ToDateTime(reader["DesiredDeliveryDate"]);
            request.RequestedVolume = Convert.ToDecimal(reader["RequestedVolume"]);

            if (reader["ActualVolume"] != DBNull.Value)
                request.ActualVolume = Convert.ToDecimal(reader["ActualVolume"]);

            request.DeliveryAddress = reader["DeliveryAddress"].ToString();
            request.Latitude = Convert.ToDouble(reader["Latitude"]);
            request.Longitude = Convert.ToDouble(reader["Longitude"]);
            request.Status = reader["Status"].ToString();

            if (reader["Notes"] != DBNull.Value)
                request.Notes = reader["Notes"].ToString();

            request.IsUrgent = Convert.ToBoolean(reader["IsUrgent"]);
            request.IsSociallySignificant = Convert.ToBoolean(reader["IsSociallySignificant"]);

            return request;
        }

        private Counterparty MapCounterpartyFromReader(NpgsqlDataReader reader)
        {
            var counterparty = new Counterparty();
            counterparty.Id = Convert.ToInt32(reader["Id"]);
            counterparty.Name = reader["Name"].ToString();
            counterparty.Inn = reader["Inn"].ToString();

            if (reader["Kpp"] != DBNull.Value)
                counterparty.Kpp = reader["Kpp"].ToString();

            counterparty.Type = reader["Type"].ToString();

            if (reader["Phone"] != DBNull.Value)
                counterparty.Phone = reader["Phone"].ToString();

            if (reader["Email"] != DBNull.Value)
                counterparty.Email = reader["Email"].ToString();

            counterparty.LegalAddress = reader["LegalAddress"].ToString();

            if (reader["Debt"] != DBNull.Value)
                counterparty.Debt = Convert.ToDecimal(reader["Debt"]);

            counterparty.IsBlocked = Convert.ToBoolean(reader["IsBlocked"]);

            return counterparty;
        }

        private Vehicle MapVehicleFromReader(NpgsqlDataReader reader)
        {
            var vehicle = new Vehicle();
            vehicle.Id = Convert.ToInt32(reader["Id"]);
            vehicle.LicensePlate = reader["LicensePlate"].ToString();
            vehicle.Make = reader["Make"].ToString();
            vehicle.Model = reader["Model"].ToString();
            vehicle.CapacityTons = Convert.ToDecimal(reader["CapacityTons"]);
            vehicle.CapacityM3 = Convert.ToDecimal(reader["CapacityM3"]);
            vehicle.IsAvailable = Convert.ToBoolean(reader["IsAvailable"]);

            return vehicle;
        }

        private Driver MapDriverFromReader(NpgsqlDataReader reader)
        {
            var driver = new Driver();
            driver.Id = Convert.ToInt32(reader["Id"]);
            driver.FullName = reader["FullName"].ToString();

            if (reader["Phone"] != DBNull.Value)
                driver.Phone = reader["Phone"].ToString();

            driver.LicenseCategory = reader["LicenseCategory"].ToString();
            driver.IsAvailable = Convert.ToBoolean(reader["IsAvailable"]);

            return driver;
        }

        private Route MapRouteFromReader(NpgsqlDataReader reader)
        {
            var route = new Route();
            route.Id = Convert.ToInt32(reader["Id"]);
            route.Date = Convert.ToDateTime(reader["Date"]);

            if (reader["VehicleId"] != DBNull.Value)
                route.VehicleId = Convert.ToInt32(reader["VehicleId"]);

            if (reader["DriverId"] != DBNull.Value)
                route.DriverId = Convert.ToInt32(reader["DriverId"]);

            route.Name = reader["Name"].ToString();
            route.DistanceKm = Convert.ToDecimal(reader["DistanceKm"]);
            route.Status = reader["Status"].ToString();

            string requestIdsJson = reader["RequestIds"].ToString();
            if (!string.IsNullOrEmpty(requestIdsJson) && requestIdsJson != "[]")
            {
                route.RequestIds = JsonSerializer.Deserialize<List<int>>(requestIdsJson);
            }
            else
            {
                route.RequestIds = new List<int>();
            }

            route.PointsSequence = reader["PointsSequence"].ToString();

            return route;
        }


        #endregion

        #region Пользователи (Users)

        /// <summary>
        /// Получить всех пользователей
        /// </summary>
        public async Task<List<User>> GetAllUsersAsync()
        {
            var users = new List<User>();

            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Users\" ORDER BY \"Username\"";
                Console.WriteLine($"Выполняется SQL: {sql}");

                using (var cmd = new NpgsqlCommand(sql, _connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        users.Add(MapUserFromReader(reader));
                    }
                }

                Console.WriteLine($"Загружено пользователей из БД: {users.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки пользователей: {ex.Message}");
                throw;
            }

            return users;
        }
        public async Task<User> GetUserByUsernameAsync(string username)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT * FROM public.\"Users\" WHERE \"Username\" = @username";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("username", username);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapUserFromReader(reader);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения пользователя: {ex.Message}");
                throw;
            }

            return null;
        }



        /// <summary>
        /// Добавить пользователя
        /// </summary>
        public async Task<int> AddUserAsync(User user)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"INSERT INTO public.""Users"" 
            (""Username"", ""PasswordHash"", ""FullName"", ""Role"", ""Email"", ""Phone"", ""IsActive"", ""CreatedAt"")
            VALUES
            (@username, @passwordHash, @fullName, @role, @email, @phone, @isActive, @createdAt)
            RETURNING ""Id"";";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("username", user.Username);
                    cmd.Parameters.AddWithValue("passwordHash", user.PasswordHash ?? "");
                    cmd.Parameters.AddWithValue("fullName", user.FullName);
                    cmd.Parameters.AddWithValue("role", user.Role);
                    cmd.Parameters.AddWithValue("email", user.Email ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("phone", user.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("isActive", user.IsActive);
                    cmd.Parameters.AddWithValue("createdAt", DateTime.Now);

                    var result = await cmd.ExecuteScalarAsync();
                    int newId = Convert.ToInt32(result);
                    Console.WriteLine($"✅ Пользователь {user.Username} добавлен в БД с ID: {newId}");
                    return newId;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка добавления пользователя в БД: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Обновить пользователя
        /// </summary>
        public async Task UpdateUserAsync(User user)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = @"UPDATE public.""Users"" SET
            ""Username"" = @username,
            ""FullName"" = @fullName,
            ""Role"" = @role,
            ""Email"" = @email,
            ""Phone"" = @phone,
            ""IsActive"" = @isActive
            WHERE ""Id"" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", user.Id);
                    cmd.Parameters.AddWithValue("username", user.Username);
                    cmd.Parameters.AddWithValue("fullName", user.FullName);
                    cmd.Parameters.AddWithValue("role", user.Role);
                    cmd.Parameters.AddWithValue("email", user.Email ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("phone", user.Phone ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("isActive", user.IsActive);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Пользователь ID {user.Id} обновлен в БД. Строк изменено: {rowsAffected}");
                }

                // Если пароль был изменен (не пустой и не null)
                if (!string.IsNullOrEmpty(user.PasswordHash))
                {
                    string sqlPassword = @"UPDATE public.""Users"" SET
                ""PasswordHash"" = @passwordHash
                WHERE ""Id"" = @id";

                    using (var cmd = new NpgsqlCommand(sqlPassword, _connection))
                    {
                        cmd.Parameters.AddWithValue("id", user.Id);
                        cmd.Parameters.AddWithValue("passwordHash", user.PasswordHash);
                        await cmd.ExecuteNonQueryAsync();
                        Console.WriteLine($"✅ Пароль пользователя ID {user.Id} обновлен");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка обновления пользователя в БД: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Удалить пользователя
        /// </summary>
        public async Task DeleteUserAsync(int id)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "DELETE FROM public.\"Users\" WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine($"✅ Пользователь ID {id} удален из БД. Строк удалено: {rowsAffected}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка удаления пользователя из БД: {ex.Message}");
                throw;
            }
        }
        /// <summary>
        /// Обновить время последнего входа
        /// </summary>
        public async Task UpdateLastLoginAsync(int userId)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "UPDATE public.\"Users\" SET \"LastLogin\" = @lastLogin WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("lastLogin", DateTime.Now);
                    cmd.Parameters.AddWithValue("id", userId);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновления времени входа: {ex.Message}");
                throw;
            }
        }
        public async Task<bool> UserExistsAsync(string username)
        {
            try
            {
                if (_connection == null || _connection.State != ConnectionState.Open)
                    await OpenConnectionAsync();

                string sql = "SELECT COUNT(*) FROM public.\"Users\" WHERE \"Username\" = @username";

                using (var cmd = new NpgsqlCommand(sql, _connection))
                {
                    cmd.Parameters.AddWithValue("username", username);
                    long count = (long)await cmd.ExecuteScalarAsync();
                    return count > 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка проверки пользователя: {ex.Message}");
                throw;
            }
        }

        private User MapUserFromReader(NpgsqlDataReader reader)
        {
            var user = new User();
            user.Id = Convert.ToInt32(reader["Id"]);
            user.Username = reader["Username"].ToString();
            user.PasswordHash = reader["PasswordHash"].ToString();
            user.FullName = reader["FullName"].ToString();
            user.Role = reader["Role"].ToString();

            if (reader["Email"] != DBNull.Value)
                user.Email = reader["Email"].ToString();

            if (reader["Phone"] != DBNull.Value)
                user.Phone = reader["Phone"].ToString();

            user.IsActive = Convert.ToBoolean(reader["IsActive"]);

            if (reader["LastLogin"] != DBNull.Value)
                user.LastLogin = Convert.ToDateTime(reader["LastLogin"]);

            if (reader["CreatedAt"] != DBNull.Value)
                user.CreatedAt = Convert.ToDateTime(reader["CreatedAt"]);

            return user;
        }
        public NpgsqlConnection GetConnection()
        {
            return _connection;
        }
        /// <summary>
        /// Обновить время последнего входа
        /// </summary>

        #endregion
    }


    }