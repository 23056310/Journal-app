using System;
using System.Data.SQLite;

namespace journal_app.Services
{
    /// <summary>
    /// Utility class to handle SQLite data type conversions safely
    /// </summary>
    public static class SQLiteHelper
    {
        public static int GetInt32(SQLiteDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            var value = reader.GetValue(ordinal);
            
            if (value is int intValue)
                return intValue;
            if (value is long longValue)
                return (int)longValue;
            if (value is string stringValue && int.TryParse(stringValue, out int parsedInt))
                return parsedInt;
            if (value is DBNull)
                throw new InvalidOperationException($"Column '{columnName}' is null");
            
            return Convert.ToInt32(value);
        }

        public static string GetString(SQLiteDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.GetString(ordinal);
        }

        public static bool GetBoolean(SQLiteDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            var value = reader.GetValue(ordinal);
            
            if (value is int intValue)
                return intValue != 0;
            if (value is long longValue)
                return longValue != 0;
            if (value is string stringValue && int.TryParse(stringValue, out int parsedInt))
                return parsedInt != 0;
            if (value is bool boolValue)
                return boolValue;
            
            return Convert.ToBoolean(value);
        }

        public static bool IsDBNull(SQLiteDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal);
        }

        public static int GetInt32(SQLiteCommand command, string sql)
        {
            using (var cmd = new SQLiteCommand(sql, command.Connection))
            {
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }
    }
}