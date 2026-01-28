using System;
using System.Data.SQLite;
using System.IO;

namespace journal_app.Services
{
    public static class DatabaseHelper
    {
        private static string _connectionString;
        
        static DatabaseHelper()
        {
            // Create the data directory if it doesn't exist
            var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JournalApp");
            Directory.CreateDirectory(dataDir);
            
            var dbPath = Path.Combine(dataDir, "journal.db");
            _connectionString = $"Data Source={dbPath};Version=3;Foreign Keys=True;";
        }

        public static void Initialize()
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();

                    // Create Users table
                    var createUserTable = @"
                        CREATE TABLE IF NOT EXISTS Users (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Username TEXT UNIQUE NOT NULL,
                            PasswordHash TEXT NOT NULL,
                            PinHash TEXT,
                            CreatedAt TEXT NOT NULL,
                            LastLoginAt TEXT
                        )";

                    using (var command = new SQLiteCommand(createUserTable, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                    
                    // Add PinHash column if it doesn't exist
                    var checkPinHashColumn = @"
                        PRAGMA table_info(Users)";
                    using (var command = new SQLiteCommand(checkPinHashColumn, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            bool hasPinHash = false;
                            while (reader.Read())
                            {
                                if (reader["name"].ToString() == "PinHash")
                                {
                                    hasPinHash = true;
                                    break;
                                }
                            }
                            reader.Close();
                            
                            if (!hasPinHash)
                            {
                                var addPinHashColumn = @"
                                    ALTER TABLE Users ADD COLUMN PinHash TEXT";
                                using (var alterCommand = new SQLiteCommand(addPinHashColumn, connection))
                                {
                                    alterCommand.ExecuteNonQuery();
                                }
                            }
                        }
                    }

                    // Create Categories table
                    var createCategoriesTable = @"
                        CREATE TABLE IF NOT EXISTS Categories (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            UserId INTEGER NOT NULL,
                            Name TEXT NOT NULL,
                            Description TEXT,
                            Color TEXT DEFAULT '#6366f1',
                            CreatedAt TEXT NOT NULL,
                            FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
                            UNIQUE(UserId, Name)
                        )";

                    using (var command = new SQLiteCommand(createCategoriesTable, connection))
                    {
                        command.ExecuteNonQuery();
                    }

                    // Create JournalEntries table
                    var createEntriesTable = @"
                        CREATE TABLE IF NOT EXISTS JournalEntries (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            UserId INTEGER NOT NULL,
                            EntryDate TEXT NOT NULL,
                            Title TEXT NOT NULL,
                            Content TEXT NOT NULL,
                            IsMarkdown INTEGER DEFAULT 1,
                            PrimaryMood INTEGER NOT NULL,
                            SecondaryMoods TEXT,
                            CategoryId INTEGER,
                            WordCount INTEGER DEFAULT 0,
                            CreatedAt TEXT NOT NULL,
                            UpdatedAt TEXT NOT NULL,
                            FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
                            FOREIGN KEY (CategoryId) REFERENCES Categories(Id) ON DELETE SET NULL,
                            UNIQUE(UserId, EntryDate)
                        )";

                    using (var command = new SQLiteCommand(createEntriesTable, connection))
                    {
                        command.ExecuteNonQuery();
                    }

                    // Create Tags table
                    var createTagsTable = @"
                        CREATE TABLE IF NOT EXISTS Tags (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT UNIQUE NOT NULL,
                            IsPreDefined INTEGER DEFAULT 0,
                            CreatedAt TEXT NOT NULL
                        )";

                    using (var command = new SQLiteCommand(createTagsTable, connection))
                    {
                        command.ExecuteNonQuery();
                    }

                    // Create EntryTags junction table
                    var createEntryTagsTable = @"
                        CREATE TABLE IF NOT EXISTS EntryTags (
                            EntryId INTEGER NOT NULL,
                            TagId INTEGER NOT NULL,
                            PRIMARY KEY (EntryId, TagId),
                            FOREIGN KEY (EntryId) REFERENCES JournalEntries(Id) ON DELETE CASCADE,
                            FOREIGN KEY (TagId) REFERENCES Tags(Id) ON DELETE CASCADE
                        )";

                    using (var command = new SQLiteCommand(createEntryTagsTable, connection))
                    {
                        command.ExecuteNonQuery();
                    }

                    // Insert predefined tags if they don't exist
                    var predefinedTags = new[] {
                        "Work", "Personal", "Family", "Friends", "Health", "Exercise", 
                        "Travel", "Food", "Music", "Books", "Movies", "Nature", "Reflection"
                    };

                    foreach (var tagName in predefinedTags)
                    {
                        var insertTag = @"
                            INSERT OR IGNORE INTO Tags (Name, IsPreDefined, CreatedAt)
                            VALUES (@Name, 1, @CreatedAt)";

                        using (var command = new SQLiteCommand(insertTag, connection))
                        {
                            command.Parameters.AddWithValue("@Name", tagName);
                            command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow.ToString("o"));
                            command.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing database: {ex.Message}");
                throw;
            }
        }

        public static SQLiteConnection GetConnection()
        {
            return new SQLiteConnection(_connectionString);
        }
    }
}