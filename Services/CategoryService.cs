using System;
using System.Collections.Generic;
using System.Data.SQLite;
using journal_app.Models;
using journal_app.Services;

namespace journal_app.Services
{
    public class CategoryService
    {
        private int _userId = 1; // Default to user ID 1 for now

        public CategoryService()
        {
            // Default constructor for DI
        }

        public CategoryService(int userId)
        {
            _userId = userId;
        }
        
        public void SetUserId(int userId)
        {
            _userId = userId;
        }
        
        public int GetUserId()
        {
            // If a user is authenticated via AppState, use that ID
            if (AppState.IsUserLoggedIn && AppState.CurrentUser != null)
            {
                return AppState.CurrentUser.Id;
            }
            // Otherwise, fall back to the internally set user ID
            return _userId;
        }
        
        // Helper method to get the current user ID
        private int GetCurrentUserId()
        {
            return GetUserId();
        }

        public List<Category> GetAllCategories()
        {
            var categories = new List<Category>();

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getAllCategories = @"
                        SELECT Id, Name, Description, Color
                        FROM Categories
                        WHERE UserId = @UserId
                        ORDER BY Name";

                    using (var command = new SQLiteCommand(getAllCategories, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                categories.Add(new Category
                                {
                                    Id = SQLiteHelper.GetInt32(reader, "Id"),
                                    Name = SQLiteHelper.GetString(reader, "Name"),
                                    Description = SQLiteHelper.IsDBNull(reader, "Description") ? null : SQLiteHelper.GetString(reader, "Description"),
                                    Color = SQLiteHelper.GetString(reader, "Color")
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                // Return empty list on error
            }

            return categories;
        }

        public Category? GetCategoryById(int categoryId)
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getCategory = @"
                        SELECT Id, Name, Description, Color
                        FROM Categories
                        WHERE Id = @CategoryId AND UserId = @UserId";

                    using (var command = new SQLiteCommand(getCategory, connection))
                    {
                        command.Parameters.AddWithValue("@CategoryId", categoryId);
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Category
                                {
                                    Id = SQLiteHelper.GetInt32(reader, "Id"),
                                    Name = SQLiteHelper.GetString(reader, "Name"),
                                    Description = SQLiteHelper.IsDBNull(reader, "Description") ? null : SQLiteHelper.GetString(reader, "Description"),
                                    Color = SQLiteHelper.GetString(reader, "Color")
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Return null on error
                Console.WriteLine($"Error getting category by ID: {ex.Message}");
            }

            return null;
        }

        public (bool Success, string Message) CreateCategory(Category category)
        {
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                return (false, "Category name is required.");
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var insertCategory = @"
                        INSERT INTO Categories (UserId, Name, Description, Color)
                        VALUES (@UserId, @Name, @Description, @Color);
                        SELECT last_insert_rowid();";

                    using (var command = new SQLiteCommand(insertCategory, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());
                        command.Parameters.AddWithValue("@Name", category.Name);
                        command.Parameters.AddWithValue("@Description", category.Description ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@Color", category.Color ?? "#6366f1");

                        var categoryId = Convert.ToInt32(command.ExecuteScalar());
                        category.Id = categoryId;
                    }
                }

                return (true, "Category created successfully.");
            }
            catch (SQLiteException ex) when (ex.Message.Contains("UNIQUE constraint failed"))
            {
                return (false, "A category with this name already exists.");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to create category: {ex.Message}");
            }
        }

        public (bool Success, string Message) UpdateCategory(Category category)
        {
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                return (false, "Category name is required.");
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var updateCategory = @"
                        UPDATE Categories
                        SET Name = @Name,
                            Description = @Description,
                            Color = @Color
                        WHERE Id = @Id AND UserId = @UserId";

                    using (var command = new SQLiteCommand(updateCategory, connection))
                    {
                        command.Parameters.AddWithValue("@Id", category.Id);
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());
                        command.Parameters.AddWithValue("@Name", category.Name);
                        command.Parameters.AddWithValue("@Description", category.Description ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@Color", category.Color ?? "#6366f1");

                        var rowsAffected = command.ExecuteNonQuery();
                        if (rowsAffected == 0)
                        {
                            return (false, "Category not found or doesn't belong to user.");
                        }
                    }
                }

                return (true, "Category updated successfully.");
            }
            catch (SQLiteException ex) when (ex.Message.Contains("UNIQUE constraint failed"))
            {
                return (false, "A category with this name already exists.");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to update category: {ex.Message}");
            }
        }

        public (bool Success, string Message) DeleteCategory(int categoryId)
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Check if category has associated entries
                    var checkEntries = @"
                        SELECT COUNT(*) 
                        FROM JournalEntries 
                        WHERE CategoryId = @CategoryId AND UserId = @UserId";

                    using (var command = new SQLiteCommand(checkEntries, connection))
                    {
                        command.Parameters.AddWithValue("@CategoryId", categoryId);
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());

                        var entryCount = Convert.ToInt32(command.ExecuteScalar());
                        if (entryCount > 0)
                        {
                            return (false, "Cannot delete category with associated journal entries.");
                        }
                    }

                    var deleteCategory = @"
                        DELETE FROM Categories
                        WHERE Id = @CategoryId AND UserId = @UserId";

                    using (var command = new SQLiteCommand(deleteCategory, connection))
                    {
                        command.Parameters.AddWithValue("@CategoryId", categoryId);
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());

                        var rowsAffected = command.ExecuteNonQuery();
                        if (rowsAffected == 0)
                        {
                            return (false, "Category not found or doesn't belong to user.");
                        }
                    }
                }

                return (true, "Category deleted successfully.");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to delete category: {ex.Message}");
            }
        }
    }
}