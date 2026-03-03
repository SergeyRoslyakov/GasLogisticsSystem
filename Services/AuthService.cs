using GasLogisticsSystem.Models;
using Npgsql;
using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace GasLogisticsSystem.Services
{
    public class AuthService
    {
        private readonly DatabaseService _databaseService;
        private User _currentUser;

        public User CurrentUser => _currentUser;

        public AuthService(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        public async Task<User> LoginAsync(string username, string password)
        {
            string hash = HashPassword(password);
            Console.WriteLine($"🔐 Попытка входа: {username}, хеш: {hash}");

            try
            {
                var connection = await _databaseService.GetConnectionAsync();

                // Сначала проверим, есть ли пользователь
                string checkSql = "SELECT * FROM public.\"Users\" WHERE \"Username\" = @username";

                using (var checkCmd = new NpgsqlCommand(checkSql, connection))
                {
                    checkCmd.Parameters.AddWithValue("username", username);

                    using (var reader = await checkCmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            string dbHash = reader["PasswordHash"].ToString();
                            bool isActive = Convert.ToBoolean(reader["IsActive"]);
                            string role = reader["Role"].ToString();

                            Console.WriteLine($"📌 Пользователь найден:");
                            Console.WriteLine($"   - Роль: {role}");
                            Console.WriteLine($"   - Активен: {isActive}");
                            Console.WriteLine($"   - Хеш в БД: {dbHash}");
                            Console.WriteLine($"   - Введенный хеш: {hash}");
                            Console.WriteLine($"   - Совпадают: {dbHash == hash}");

                            reader.Close();

                            // Теперь проверяем с паролем
                            if (dbHash == hash)
                            {
                                // Получаем полные данные пользователя
                                string loginSql = "SELECT * FROM public.\"Users\" WHERE \"Username\" = @username AND \"PasswordHash\" = @hash";

                                using (var loginCmd = new NpgsqlCommand(loginSql, connection))
                                {
                                    loginCmd.Parameters.AddWithValue("username", username);
                                    loginCmd.Parameters.AddWithValue("hash", hash);

                                    using (var loginReader = await loginCmd.ExecuteReaderAsync())
                                    {
                                        if (await loginReader.ReadAsync())
                                        {
                                            _currentUser = new User
                                            {
                                                Id = Convert.ToInt32(loginReader["Id"]),
                                                Username = loginReader["Username"].ToString(),
                                                FullName = loginReader["FullName"].ToString(),
                                                Role = loginReader["Role"].ToString(),
                                                Email = loginReader["Email"] == DBNull.Value ? null : loginReader["Email"].ToString(),
                                                Phone = loginReader["Phone"] == DBNull.Value ? null : loginReader["Phone"].ToString(),
                                                IsActive = true,
                                                LastLogin = DateTime.Now
                                            };

                                            Console.WriteLine($"✅ Успешный вход: {username}");
                                            return _currentUser;
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            Console.WriteLine($"❌ Пользователь {username} не найден");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка входа: {ex.Message}");
            }

            return null;
        }

        private async Task UpdateLastLoginAsync(int userId)
        {
            try
            {
                var connection = await _databaseService.GetConnectionAsync();

                string sql = "UPDATE public.\"Users\" SET \"LastLogin\" = @lastLogin WHERE \"Id\" = @id";

                using (var cmd = new NpgsqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("lastLogin", DateTime.Now);
                    cmd.Parameters.AddWithValue("id", userId);
                    await cmd.ExecuteNonQueryAsync();
                }

                Console.WriteLine($"✅ Обновлено время входа для пользователя ID: {userId}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновления времени входа: {ex.Message}");
                // Не пробрасываем исключение, чтобы не мешать входу
            }
        }

        public void Logout()
        {
            _currentUser = null;
        }

        public bool HasPermission(params string[] allowedRoles)
        {
            if (_currentUser == null) return false;
            foreach (var role in allowedRoles)
            {
                if (_currentUser.Role == role) return true;
            }
            return false;
        }
    }
}