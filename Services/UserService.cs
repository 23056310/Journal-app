using System;
using System.Data.SQLite;
using System.Security.Cryptography;
using System.Text;
using BCrypt.Net;
using journal_app.Models;
using journal_app.Services;

namespace journal_app.Services
{
    public class UserService
    {
        public UserService()
        {
            // Default constructor for DI
        }
        public static (bool Success, User? User, string Message) Register(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return (false, null, "Username and password are required.");
            }

            if (username.Length < 3)
            {
                return (false, null, "Username must be at least 3 characters.");
            }

            if (password.Length < 6)
            {
                return (false, null, "Password must be at least 6 characters.");
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Check if username already exists
                    var checkUser = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                    using (var command = new SQLiteCommand(checkUser, connection))
                    {
                        command.Parameters.AddWithValue("@Username", username);
                        var count = Convert.ToInt32(command.ExecuteScalar());
                        if (count > 0)
                        {
                            return (false, null, "Username already exists.");
                        }
                    }

                    // Hash password using BCrypt
                    var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

                    // Insert new user
                    var insertUser = @"
                        INSERT INTO Users (Username, PasswordHash, PinHash, CreatedAt)
                        VALUES (@Username, @PasswordHash, @PinHash, @CreatedAt);
                        SELECT last_insert_rowid();";

                    using (var command = new SQLiteCommand(insertUser, connection))
                    {
                        command.Parameters.AddWithValue("@Username", username);
                        command.Parameters.AddWithValue("@PasswordHash", passwordHash);
                        command.Parameters.AddWithValue("@PinHash", (object?)null); // Initially no PIN
                        command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow.ToString("o"));

                        var userId = Convert.ToInt32(command.ExecuteScalar());

                        var user = new User
                        {
                            Id = userId,
                            Username = username,
                            CreatedAt = DateTime.UtcNow
                        };

                        return (true, user, "Registration successful.");
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, null, $"Registration failed: {ex.Message}");
            }
        }

        public static (bool Success, User? User, string Message) Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return (false, null, "Username and password are required.");
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getUser = @"
                        SELECT Id, Username, PasswordHash, PinHash, CreatedAt, LastLoginAt
                        FROM Users
                        WHERE Username = @Username";

                    using (var command = new SQLiteCommand(getUser, connection))
                    {
                        command.Parameters.AddWithValue("@Username", username);

                        using (var reader = command.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return (false, null, "Invalid username or password.");
                            }

                            var id = SQLiteHelper.GetInt32(reader, "Id");
                            var dbUsername = SQLiteHelper.GetString(reader, "Username");
                            var passwordHash = SQLiteHelper.GetString(reader, "PasswordHash");
                            var pinHash = SQLiteHelper.IsDBNull(reader, "PinHash") ? null : SQLiteHelper.GetString(reader, "PinHash");
                            var createdAt = DateTime.Parse(SQLiteHelper.GetString(reader, "CreatedAt"));
                            var lastLoginAt = SQLiteHelper.IsDBNull(reader, "LastLoginAt") ? (DateTime?)null : DateTime.Parse(SQLiteHelper.GetString(reader, "LastLoginAt"));

                            // Verify password using BCrypt
                            if (!BCrypt.Net.BCrypt.Verify(password, passwordHash))
                            {
                                return (false, null, "Invalid username or password.");
                            }

                            // Update last login time
                            UpdateLastLogin(id, connection);

                            var user = new User
                            {
                                Id = id,
                                Username = dbUsername,
                                PinHash = pinHash,
                                CreatedAt = createdAt,
                                LastLoginAt = lastLoginAt
                            };

                            return (true, user, "Login successful.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, null, $"Login failed: {ex.Message}");
            }
        }

        private static void UpdateLastLogin(int userId, SQLiteConnection connection)
        {
            var updateLastLogin = @"
                UPDATE Users
                SET LastLoginAt = @LastLoginAt
                WHERE Id = @UserId";

            using (var command = new SQLiteCommand(updateLastLogin, connection))
            {
                command.Parameters.AddWithValue("@LastLoginAt", DateTime.UtcNow.ToString("o"));
                command.Parameters.AddWithValue("@UserId", userId);
                command.ExecuteNonQuery();
            }
        }

        public static User? GetUserById(int userId)
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getUser = @"
                        SELECT Id, Username, PinHash, CreatedAt, LastLoginAt
                        FROM Users
                        WHERE Id = @UserId";

                    using (var command = new SQLiteCommand(getUser, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = SQLiteHelper.GetInt32(reader, "Id"),
                                    Username = SQLiteHelper.GetString(reader, "Username"),
                                    PinHash = SQLiteHelper.IsDBNull(reader, "PinHash") ? null : SQLiteHelper.GetString(reader, "PinHash"),
                                    CreatedAt = DateTime.Parse(SQLiteHelper.GetString(reader, "CreatedAt")),
                                    LastLoginAt = SQLiteHelper.IsDBNull(reader, "LastLoginAt") ? (DateTime?)null : DateTime.Parse(SQLiteHelper.GetString(reader, "LastLoginAt"))
                                };
                            }
                        }
                    }
                }
            }
            catch
            {
                return null;
            }

            return null;
        }

        public static (bool Success, string Message) SetUserPin(int userId, string pin)
        {
            if (!PinService.IsValidPin(pin))
            {
                return (false, "PIN must be 4 digits.");
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var hash = PinService.HashPin(pin);
                    
                    var updatePin = @"
                        UPDATE Users 
                        SET PinHash = @PinHash 
                        WHERE Id = @UserId";

                    using (var command = new SQLiteCommand(updatePin, connection))
                    {
                        command.Parameters.AddWithValue("@PinHash", hash);
                        command.Parameters.AddWithValue("@UserId", userId);
                        
                        var rowsAffected = command.ExecuteNonQuery();
                        
                        if (rowsAffected > 0)
                        {
                            return (true, "PIN set successfully.");
                        }
                        else
                        {
                            return (false, "User not found.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, $"Error setting PIN: {ex.Message}");
            }
        }

        public static (bool Success, string Message) VerifyUserPin(int userId, string pin)
        {
            if (string.IsNullOrWhiteSpace(pin))
            {
                return (false, "PIN is required.");
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getPinHash = @"
                        SELECT PinHash 
                        FROM Users 
                        WHERE Id = @UserId";

                    using (var command = new SQLiteCommand(getPinHash, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var pinHash = SQLiteHelper.IsDBNull(reader, "PinHash") ? null : SQLiteHelper.GetString(reader, "PinHash");
                                
                                if (string.IsNullOrEmpty(pinHash))
                                {
                                    return (false, "No PIN set for this user.");
                                }

                                if (PinService.VerifyPin(pin, pinHash))
                                {
                                    return (true, "PIN verified successfully.");
                                }
                                else
                                {
                                    return (false, "Incorrect PIN.");
                                }
                            }
                            else
                            {
                                return (false, "User not found.");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, $"Error verifying PIN: {ex.Message}");
            }
        }

        public static (bool Success, string Message) RemoveUserPin(int userId)
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var removePin = @"
                        UPDATE Users 
                        SET PinHash = NULL 
                        WHERE Id = @UserId";

                    using (var command = new SQLiteCommand(removePin, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);
                        
                        var rowsAffected = command.ExecuteNonQuery();
                        
                        if (rowsAffected > 0)
                        {
                            return (true, "PIN removed successfully.");
                        }
                        else
                        {
                            return (false, "User not found.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, $"Error removing PIN: {ex.Message}");
            }
        }
    }
}