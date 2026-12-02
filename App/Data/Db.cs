using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace VeloDrive.Data
{
    /// <summary>Подключение к базе данных SQLite (файл Data\VeloDrive.db рядом с программой).</summary>
    public static class Db
    {
        private static readonly string connectionString = BuildConnectionString();

        public static SqliteConnection OpenConnection()
        {
            SqliteConnection connection = new SqliteConnection(connectionString);
            connection.Open();

            // В SQLite внешние ключи проверяются, только если включить это для каждого соединения
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA foreign_keys = ON;";
                command.ExecuteNonQuery();
            }

            return connection;
        }

        private static string BuildConnectionString()
        {
            SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder();
            builder.DataSource = Path.Combine(AppContext.BaseDirectory, "Data", "VeloDrive.db");
            builder.Mode = SqliteOpenMode.ReadWrite;
            return builder.ToString();
        }
    }
}
