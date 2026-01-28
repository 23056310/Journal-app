using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;
using journal_app.Models;
using journal_app.Services;
using Microsoft.VisualBasic;

namespace journal_app.Services
{
    public class JournalService
    {
        private int _userId = 1; // Default to user ID 1 for now

        public JournalService()
        {
            // Default constructor for DI
        }

        public JournalService(int userId)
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

        public (bool Success, string Message) SaveEntry(JournalEntry entry)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.Title) || string.IsNullOrWhiteSpace(entry.Content))
            {
                return (false, "Title and content are required.");
            }

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Start transaction for consistency
                    using (var transaction = connection.BeginTransaction())
                    {
                        // Check if entry exists for this date
                        var checkEntry = @"
                            SELECT Id FROM JournalEntries
                            WHERE UserId = @UserId AND EntryDate = @EntryDate";

                        int? existingEntryId = null;
                        using (var command = new SQLiteCommand(checkEntry, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@UserId", GetCurrentUserId());
                            command.Parameters.AddWithValue("@EntryDate", entry.Date.ToString("yyyy-MM-dd"));

                            var result = command.ExecuteScalar();
                            if (result != null)
                            {
                                existingEntryId = Convert.ToInt32(result);
                            }
                        }

                        if (existingEntryId.HasValue)
                        {
                            // Update existing entry
                            return UpdateEntry(existingEntryId.Value, entry, connection, transaction);
                        }
                        else
                        {
                            // Insert new entry
                            return InsertEntry(entry, connection, transaction);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, $"Failed to save entry: {ex.Message}");
            }
        }

        private (bool Success, string Message) UpdateEntry(int entryId, JournalEntry entry, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            try
            {
                // Update entry
                var updateEntry = @"
                    UPDATE JournalEntries
                    SET Title = @Title,
                        Content = @Content,
                        IsMarkdown = @IsMarkdown,
                        PrimaryMood = @PrimaryMood,
                        SecondaryMoods = @SecondaryMoods,
                        CategoryId = @CategoryId,
                        WordCount = @WordCount,
                        UpdatedAt = @UpdatedAt
                    WHERE Id = @Id";

                using (var command = new SQLiteCommand(updateEntry, connection, transaction))
                {
                    command.Parameters.AddWithValue("@Id", entryId);
                    command.Parameters.AddWithValue("@Title", entry.Title);
                    command.Parameters.AddWithValue("@Content", entry.Content);
                    command.Parameters.AddWithValue("@IsMarkdown", entry.IsMarkdown ? 1 : 0);
                    command.Parameters.AddWithValue("@PrimaryMood", (int)entry.PrimaryMood);
                    command.Parameters.AddWithValue("@SecondaryMoods", string.Join(",", entry.SecondaryMoods.Select(m => (int)m)));
                    command.Parameters.AddWithValue("@CategoryId", entry.CategoryId ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@WordCount", entry.WordCount);
                    command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow.ToString("o"));

                    command.ExecuteNonQuery();
                }

                // Update tags
                UpdateEntryTags(entryId, entry.Tags, connection, transaction);

                transaction.Commit();
                return (true, "Entry updated successfully.");
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return (false, $"Failed to update entry: {ex.Message}");
            }
        }

        private (bool Success, string Message) InsertEntry(JournalEntry entry, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            try
            {
                // Insert entry
                var insertEntry = @"
                    INSERT INTO JournalEntries (
                        UserId, EntryDate, Title, Content, IsMarkdown, 
                        PrimaryMood, SecondaryMoods, CategoryId, WordCount, 
                        CreatedAt, UpdatedAt
                    )
                    VALUES (
                        @UserId, @EntryDate, @Title, @Content, @IsMarkdown,
                        @PrimaryMood, @SecondaryMoods, @CategoryId, @WordCount,
                        @CreatedAt, @UpdatedAt
                    );
                    SELECT last_insert_rowid();";

                int entryId;
                using (var command = new SQLiteCommand(insertEntry, connection, transaction))
                {
                    command.Parameters.AddWithValue("@UserId", GetCurrentUserId());
                    command.Parameters.AddWithValue("@EntryDate", entry.Date.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@Title", entry.Title);
                    command.Parameters.AddWithValue("@Content", entry.Content);
                    command.Parameters.AddWithValue("@IsMarkdown", entry.IsMarkdown ? 1 : 0);
                    command.Parameters.AddWithValue("@PrimaryMood", (int)entry.PrimaryMood);
                    command.Parameters.AddWithValue("@SecondaryMoods", string.Join(",", entry.SecondaryMoods.Select(m => (int)m)));
                    command.Parameters.AddWithValue("@CategoryId", entry.CategoryId ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@WordCount", entry.WordCount);
                    command.Parameters.AddWithValue("@CreatedAt", DateTime.UtcNow.ToString("o"));
                    command.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow.ToString("o"));

                    entryId = Convert.ToInt32(command.ExecuteScalar());
                }

                // Insert tags
                InsertEntryTags(entryId, entry.Tags, connection, transaction);

                transaction.Commit();
                return (true, "Entry created successfully.");
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return (false, $"Failed to create entry: {ex.Message}");
            }
        }

        private void UpdateEntryTags(int entryId, List<Tag> tags, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            // Delete existing tags for this entry
            var deleteTags = "DELETE FROM EntryTags WHERE EntryId = @EntryId";
            using (var command = new SQLiteCommand(deleteTags, connection, transaction))
            {
                command.Parameters.AddWithValue("@EntryId", entryId);
                command.ExecuteNonQuery();
            }

            // Insert new tags
            InsertEntryTags(entryId, tags, connection, transaction);
        }

        private void InsertEntryTags(int entryId, List<Tag> tags, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            foreach (var tag in tags)
            {
                // Get or create tag
                int tagId = GetOrCreateTag(tag.Name, tag.IsPreDefined, connection, transaction);

                // Insert into EntryTags
                var insertEntryTag = @"
                    INSERT OR IGNORE INTO EntryTags (EntryId, TagId)
                    VALUES (@EntryId, @TagId)";

                using (var command = new SQLiteCommand(insertEntryTag, connection, transaction))
                {
                    command.Parameters.AddWithValue("@EntryId", entryId);
                    command.Parameters.AddWithValue("@TagId", tagId);
                    command.ExecuteNonQuery();
                }
            }
        }

        private int GetOrCreateTag(string tagName, bool isPreDefined, SQLiteConnection connection, SQLiteTransaction transaction)
        {
            // Check if tag exists
            var getTag = "SELECT Id FROM Tags WHERE Name = @Name";
            using (var command = new SQLiteCommand(getTag, connection, transaction))
            {
                command.Parameters.AddWithValue("@Name", tagName);
                var result = command.ExecuteScalar();
                if (result != null)
                {
                    return Convert.ToInt32(result);
                }
            }

            // Insert new tag
            var insertTag = @"
                INSERT INTO Tags (Name, IsPreDefined)
                VALUES (@Name, @IsPreDefined);
                SELECT last_insert_rowid();";

            using (var command = new SQLiteCommand(insertTag, connection, transaction))
            {
                command.Parameters.AddWithValue("@Name", tagName);
                command.Parameters.AddWithValue("@IsPreDefined", isPreDefined ? 1 : 0);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public List<JournalEntry> GetEntriesByDateRange(DateTime startDate, DateTime endDate)
        {
            var entries = new List<JournalEntry>();

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getEntries = @"
                        SELECT e.Id, e.EntryDate, e.Title, e.Content, e.IsMarkdown,
                               e.PrimaryMood, e.SecondaryMoods, e.CategoryId, e.WordCount,
                               e.CreatedAt, e.UpdatedAt, c.Name as CategoryName, c.Color as CategoryColor
                        FROM JournalEntries e
                        LEFT JOIN Categories c ON e.CategoryId = c.Id
                        WHERE e.UserId = @UserId
                          AND e.EntryDate >= @StartDate
                          AND e.EntryDate <= @EndDate
                        ORDER BY e.EntryDate DESC";

                    using (var command = new SQLiteCommand(getEntries, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());
                        command.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
                        command.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                entries.Add(ReadEntryFromReader(reader));
                            }
                        }
                    }

                    // Load tags for each entry
                    foreach (var entry in entries)
                    {
                        entry.Tags = GetEntryTags(entry.Id, connection);
                    }
                }
            }
            catch
            {
                // Return empty list on error
            }

            return entries;
        }

        public JournalEntry? GetEntryByDate(DateTime date)
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getEntry = @"
                        SELECT e.Id, e.EntryDate, e.Title, e.Content, e.IsMarkdown,
                               e.PrimaryMood, e.SecondaryMoods, e.CategoryId, e.WordCount,
                               e.CreatedAt, e.UpdatedAt, c.Name as CategoryName, c.Color as CategoryColor
                        FROM JournalEntries e
                        LEFT JOIN Categories c ON e.CategoryId = c.Id
                        WHERE e.UserId = @UserId AND e.EntryDate = @EntryDate";

                    using (var command = new SQLiteCommand(getEntry, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());
                        command.Parameters.AddWithValue("@EntryDate", date.ToString("yyyy-MM-dd"));

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var entry = ReadEntryFromReader(reader);
                                entry.Tags = GetEntryTags(entry.Id, connection);
                                return entry;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading entry by date: {ex.Message}");
                // Return null on error
            }

            return null;
        }

        private JournalEntry ReadEntryFromReader(SQLiteDataReader reader)
        {
            var entry = new JournalEntry
            {
                Id = SQLiteHelper.GetInt32(reader, "Id"),
                Date = DateTime.Parse(SQLiteHelper.GetString(reader, "EntryDate")),
                Title = SQLiteHelper.GetString(reader, "Title"),
                Content = SQLiteHelper.GetString(reader, "Content"),
                IsMarkdown = SQLiteHelper.GetBoolean(reader, "IsMarkdown"),
                PrimaryMood = (MoodType)SQLiteHelper.GetInt32(reader, "PrimaryMood"),
                CategoryId = SQLiteHelper.IsDBNull(reader, "CategoryId") ? (int?)null : SQLiteHelper.GetInt32(reader, "CategoryId"),
                WordCount = SQLiteHelper.GetInt32(reader, "WordCount"),
                CreatedAt = DateTime.Parse(SQLiteHelper.GetString(reader, "CreatedAt")),
                UpdatedAt = DateTime.Parse(SQLiteHelper.GetString(reader, "UpdatedAt"))
            };

            // Parse secondary moods
            if (!SQLiteHelper.IsDBNull(reader, "SecondaryMoods"))
            {
                var secondaryMoodsStr = SQLiteHelper.GetString(reader, "SecondaryMoods");
                if (!string.IsNullOrWhiteSpace(secondaryMoodsStr))
                {
                    entry.SecondaryMoods = secondaryMoodsStr
                        .Split(',')
                        .Select(int.Parse)
                        .Select(i => (MoodType)i)
                        .ToList();
                }
            }

            // Set category if exists
            if (!SQLiteHelper.IsDBNull(reader, "CategoryName"))
            {
                entry.Category = new Category
                {
                    Id = entry.CategoryId ?? 0,
                    Name = SQLiteHelper.GetString(reader, "CategoryName"),
                    Color = SQLiteHelper.GetString(reader, "CategoryColor")
                };
            }

            return entry;
        }

        private List<Tag> GetEntryTags(int entryId, SQLiteConnection connection)
        {
            var tags = new List<Tag>();

            var getTags = @"
                SELECT t.Id, t.Name, t.IsPreDefined
                FROM Tags t
                INNER JOIN EntryTags et ON t.Id = et.TagId
                WHERE et.EntryId = @EntryId";

            using (var command = new SQLiteCommand(getTags, connection))
            {
                command.Parameters.AddWithValue("@EntryId", entryId);

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tags.Add(new Tag
                        {
                            Id = SQLiteHelper.GetInt32(reader, "Id"),
                            Name = SQLiteHelper.GetString(reader, "Name"),
                            IsPreDefined = SQLiteHelper.GetBoolean(reader, "IsPreDefined")
                        });
                    }
                }
            }

            return tags;
        }

        public (int CurrentStreak, int LongestStreak) GetStreaks()
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getDates = @"
                        SELECT EntryDate
                        FROM JournalEntries
                        WHERE UserId = @UserId
                        ORDER BY EntryDate DESC";

                    var dates = new List<DateTime>();
                    using (var command = new SQLiteCommand(getDates, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                dates.Add(DateTime.Parse(SQLiteHelper.GetString(reader, "EntryDate")));
                            }
                        }
                    }

                    return CalculateStreaks(dates);
                }
            }
            catch
            {
                return (0, 0);
            }
        }

        private (int CurrentStreak, int LongestStreak) CalculateStreaks(List<DateTime> dates)
        {
            if (dates.Count == 0)
                return (0, 0);

            var currentStreak = 0;
            var longestStreak = 0;
            var currentDate = DateTime.Today;

            // Check if last entry was today or yesterday
            if (dates[0] == currentDate)
            {
                currentStreak = 1;
            }
            else if (dates[0] == currentDate.AddDays(-1))
            {
                currentStreak = 1;
            }

            var tempStreak = currentStreak;

            for (int i = 0; i < dates.Count - 1; i++)
            {
                var current = dates[i];
                var next = dates[i + 1];
                var diff = (current - next).Days;

                if (diff == 1) // Consecutive days
                {
                    tempStreak++;
                    if (tempStreak > longestStreak)
                    {
                        longestStreak = tempStreak;
                    }
                }
                else
                {
                    if (tempStreak > longestStreak)
                    {
                        longestStreak = tempStreak;
                    }
                    tempStreak = 1;
                }
            }

            if (longestStreak == 0 && dates.Count > 0)
            {
                longestStreak = 1;
            }

            return (currentStreak, longestStreak);
        }

        public Dictionary<MoodType, int> GetMoodStatistics()
        {
            var moodStats = new Dictionary<MoodType, int>();

            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getMoods = @"
                        SELECT PrimaryMood, COUNT(*) as Count
                        FROM JournalEntries
                        WHERE UserId = @UserId
                        GROUP BY PrimaryMood";

                    using (var command = new SQLiteCommand(getMoods, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var mood = (MoodType)SQLiteHelper.GetInt32(reader, "PrimaryMood");
                                var count = SQLiteHelper.GetInt32(reader, "Count");
                                moodStats[mood] = count;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Return empty dictionary on error
            }

            return moodStats;
        }

        public (int TotalEntries, int AverageWordCount) GetEntryStatistics()
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    var getStats = @"
                        SELECT COUNT(*) as TotalEntries, AVG(WordCount) as AvgWordCount
                        FROM JournalEntries
                        WHERE UserId = @UserId";

                    using (var command = new SQLiteCommand(getStats, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", GetCurrentUserId());

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var totalEntries = SQLiteHelper.GetInt32(reader, "TotalEntries");
                                var avgWordCount = SQLiteHelper.IsDBNull(reader, "AvgWordCount") ? 0 : (int)Math.Round(Convert.ToDouble(reader["AvgWordCount"]));
                                return (totalEntries, avgWordCount);
                            }
                        }
                    }
                }
            }
            catch
            {
                return (0, 0);
            }

            return (0, 0);
        }

        public (bool Success, string Message) DeleteEntry(int entryId)
        {
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Start transaction for consistency
                    using (var transaction = connection.BeginTransaction())
                    {
                        // Delete entry tags first (due to foreign key constraint)
                        var deleteTags = "DELETE FROM EntryTags WHERE EntryId = @EntryId";
                        using (var command = new SQLiteCommand(deleteTags, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@EntryId", entryId);
                            command.ExecuteNonQuery();
                        }

                        // Delete the journal entry
                        var deleteEntry = @"
                            DELETE FROM JournalEntries
                            WHERE Id = @EntryId AND UserId = @UserId";
                        using (var command = new SQLiteCommand(deleteEntry, connection, transaction))
                        {
                            command.Parameters.AddWithValue("@EntryId", entryId);
                            command.Parameters.AddWithValue("@UserId", GetCurrentUserId());
                            int rowsAffected = command.ExecuteNonQuery();

                            if (rowsAffected > 0)
                            {
                                transaction.Commit();
                                return (true, "Entry deleted successfully.");
                            }
                            else
                            {
                                transaction.Rollback();
                                return (false, "Entry not found or you don't have permission to delete it.");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (false, $"Failed to delete entry: {ex.Message}");
            }
        }
    }
}