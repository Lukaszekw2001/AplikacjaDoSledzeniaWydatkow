using System;
using System.Collections.Generic;
using System.Data.SQLite;
using Aplikacja_do_sledzenia_wydatkow.Models;
using Aplikacja_do_sledzenia_wydatkow.Models;

namespace Aplikacja_do_sledzenia_wydatkow.Services
{
    public static class DatabaseService
    {
        public static string ConnectionString = "Data Source=budgetApp.db";

        public static SQLiteConnection GetConnection()
        {
            return new SQLiteConnection(ConnectionString);
        }

        // Dodaj nowy wydatek
        public static void AddExpense(Expense expense)
        {
            using var connection = new SQLiteConnection(ConnectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
        INSERT INTO Expenses (Amount, CategoryId, Date, Description, UserId) 
        VALUES (@amount, @categoryId, @date, @description, @userId)";

            command.Parameters.AddWithValue("@amount", expense.Amount);
            command.Parameters.AddWithValue("@categoryId", expense.CategoryId);
            command.Parameters.AddWithValue("@date", expense.Date);
            command.Parameters.AddWithValue("@description", expense.Description);
            command.Parameters.AddWithValue("@userId", expense.UserId);

            command.ExecuteNonQuery();
        }

        // Zaktualizuj istniej¹cy wydatek
        public static void UpdateExpense(Expense expense)
        {
            using var connection = new SQLiteConnection(ConnectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
        UPDATE Expenses 
        SET Amount = @amount, 
            CategoryId = @categoryId, 
            Date = @date, 
            Description = @description 
        WHERE Id = @id";

            command.Parameters.AddWithValue("@amount", expense.Amount);
            command.Parameters.AddWithValue("@categoryId", expense.CategoryId);
            command.Parameters.AddWithValue("@date", expense.Date);
            command.Parameters.AddWithValue("@description", expense.Description);
            command.Parameters.AddWithValue("@id", expense.Id);

            command.ExecuteNonQuery();
        }

        // Pobierz wszystkie wydatki u¿ytkownika
        public static List<Expense> GetExpensesByUser(int userId)
        {
            var expenses = new List<Expense>();

            using var connection = GetConnection();
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Amount, Date, Description, CategoryId, UserId FROM Expenses WHERE UserId = @userId";
            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                expenses.Add(new Expense
                {
                    Id = reader.GetInt32(0),
                    Amount = reader.GetDouble(1),
                    Date = DateTime.Parse(reader.GetString(2)),
                    Description = reader.GetString(3),
                    CategoryId = reader.GetInt32(4),
                    UserId = reader.GetInt32(5)
                });
            }

            return expenses;
        }

        public static List<Expense> GetExpensesByUserId(int userId)
        {
            var expenses = new List<Expense>();

            using (var connection = new SQLiteConnection(ConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = @"
            SELECT e.Id, e.Amount, e.Date, e.Description, e.CategoryId, c.Name
            FROM Expenses e
            LEFT JOIN Categories c ON e.CategoryId = c.Id
            WHERE e.UserId = @userId";

                command.Parameters.AddWithValue("@userId", userId);

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        expenses.Add(new Expense
                        {
                            Id = reader.GetInt32(0),
                            Amount = reader.GetDouble(1),
                            Date = DateTime.Parse(reader.GetString(2)),
                            Description = reader.GetString(3),
                            CategoryId = reader.GetInt32(4),
                            CategoryName = reader.IsDBNull(5) ? "Brak kategorii" : reader.GetString(5),
                            UserId = userId
                        });
                    }
                }
            }

            return expenses;
        }

        // Pobierz konkretny wydatek po ID
        public static Expense GetExpenseById(int expenseId)
        {
            using var connection = new SQLiteConnection(ConnectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Amount, Date, Description, CategoryId, UserId FROM Expenses WHERE Id = @id";
            command.Parameters.AddWithValue("@id", expenseId);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return new Expense
                {
                    Id = reader.GetInt32(0),
                    Amount = reader.GetDouble(1),
                    Date = DateTime.Parse(reader.GetString(2)),
                    Description = reader.GetString(3),
                    CategoryId = reader.GetInt32(4),
                    UserId = reader.GetInt32(5)
                };
            }

            return null;
        }


        // Usuñ wydatek
        public static void DeleteExpense(int expenseId)
        {
            using var connection = GetConnection();
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Expenses WHERE Id = @id";
            command.Parameters.AddWithValue("@id", expenseId);
            command.ExecuteNonQuery();
        }

        // Dodaj kategoriê lub pobierz jej ID
        public static int GetOrCreateCategoryId(string categoryName, int userId)
        {
            using var connection = new SQLiteConnection(ConnectionString);
            connection.Open();

            var checkCommand = connection.CreateCommand();
            checkCommand.CommandText = "SELECT Id FROM Categories WHERE Name = @name AND UserId = @userId";
            checkCommand.Parameters.AddWithValue("@name", categoryName);
            checkCommand.Parameters.AddWithValue("@userId", userId);

            var result = checkCommand.ExecuteScalar();
            if (result != null)
            {
                return Convert.ToInt32(result);
            }

            var insertCommand = connection.CreateCommand();
            insertCommand.CommandText = "INSERT INTO Categories (Name, UserId) VALUES (@name, @userId); SELECT last_insert_rowid();";
            insertCommand.Parameters.AddWithValue("@name", categoryName);
            insertCommand.Parameters.AddWithValue("@userId", userId);

            return Convert.ToInt32(insertCommand.ExecuteScalar());
        }

        // Pobierz nazwê kategorii po jej ID
        public static string GetCategoryNameById(int categoryId)
        {
            using var connection = new SQLiteConnection(ConnectionString);
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Name FROM Categories WHERE Id = @id";
            command.Parameters.AddWithValue("@id", categoryId);

            using var reader = command.ExecuteReader();
            return reader.Read() ? reader.GetString(0) : string.Empty;
        }

        // Pobierz listê kategorii u¿ytkownika
        public static List<string> GetCategoriesByUser(int userId)
        {
            var categories = new List<string>();

            using var connection = GetConnection();
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Name FROM Categories WHERE UserId = @userId";
            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                categories.Add(reader.GetString(0));
            }

            return categories;
        }

        public static List<ExpenseDisplayModel> GetExpensesWithCategoryNameByUser(int userId)
        {
            var expenses = new List<ExpenseDisplayModel>();

            using (var connection = new SQLiteConnection(ConnectionString))
            {
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = @"
            SELECT e.Id, e.Amount, e.Date, e.Description, c.Name as CategoryName
            FROM Expenses e
            JOIN Categories c ON e.CategoryId = c.Id
            WHERE e.UserId = @userId;
        ";
                command.Parameters.AddWithValue("@userId", userId);

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        expenses.Add(new ExpenseDisplayModel
                        {
                            Id = reader.GetInt32(0),
                            Amount = reader.GetDouble(1),
                            Date = DateTime.Parse(reader.GetString(2)),
                            Description = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            CategoryName = reader.GetString(4)
                        });
                    }
                }
            }

            return expenses;
        }

        public static List<ExpenseDisplayModel> GetExpensesWithCategory()
        {
            var expenses = new List<ExpenseDisplayModel>();

            using (var connection = new SQLiteConnection(ConnectionString))
            {
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = @"
            SELECT e.Id, e.Amount, e.Date, e.Description, e.UserId, c.Name as CategoryName
            FROM Expenses e
            JOIN Categories c ON e.CategoryId = c.Id;
        ";

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        expenses.Add(new ExpenseDisplayModel
                        {
                            Id = reader.GetInt32(0),
                            Amount = reader.GetDouble(1),
                            Date = DateTime.Parse(reader.GetString(2)),
                            Description = reader.GetString(3),
                            UserId = reader.GetInt32(4),
                            CategoryName = reader.GetString(5)
                        });
                    }
                }
            }

            return expenses;
        }
    }
}