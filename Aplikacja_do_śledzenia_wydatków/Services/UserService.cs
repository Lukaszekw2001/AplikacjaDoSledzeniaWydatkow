using Aplikacja_do_sledzenia_wydatkow.Services;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;

namespace Aplikacja_do_sledzenia_wydatkow.Services
{
    public static class UserService
    {
        public static bool Register(string username, string password)
        {
            using var connection = DatabaseService.GetConnection();
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO Users (Username, PasswordHash) VALUES (@username, @passwordHash)";
            command.Parameters.AddWithValue("@username", username);
            command.Parameters.AddWithValue("@passwordHash", HashPassword(password));
            System.Diagnostics.Debug.WriteLine($"s  REJESTRACJA: {username} | HASH: {HashPassword(password)}");

            try
            {
                command.ExecuteNonQuery();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool Login(string username, string password)
        {
            using var connection = DatabaseService.GetConnection();
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT PasswordHash FROM Users WHERE Username = @username";
            command.Parameters.AddWithValue("@username", username);
            System.Diagnostics.Debug.WriteLine($"  LOGOWANIE: {username} | HASH: {HashPassword(password)}");
            var reader = command.ExecuteReader();
            if (reader.Read())
            {
                var storedHash = reader.GetString(0);
                System.Diagnostics.Debug.WriteLine($"  PORÓWNUJEMY Z: {storedHash}");
                return storedHash == HashPassword(password);
            }
            return false;
        }
        public static int GetUserIdByUsername(string username)
        {
            using var connection = DatabaseService.GetConnection();
            connection.Open();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Id FROM Users WHERE Username = @username";
            cmd.Parameters.AddWithValue("@username", username);

            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}