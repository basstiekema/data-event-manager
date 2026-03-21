using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace DataEventManager.Core.Database
{
    public class SqliteDb
    {
        private static readonly string DbFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DataEventManager");

        private static readonly string DbPath = Path.Combine(DbFolder, "data.db");

        public static string ConnectionString => $"Data Source={DbPath}";

        public static void Initialize()
        {
            Directory.CreateDirectory(DbFolder);

            using (var conn = new SqliteConnection(ConnectionString))
            {
                conn.Open();

                var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Events (
                        Id TEXT PRIMARY KEY,
                        Name TEXT NOT NULL,
                        Query TEXT NOT NULL DEFAULT '',
                        ConnectionFilter TEXT,
                        SortOrder INTEGER NOT NULL DEFAULT 0,
                        Category TEXT,
                        Description TEXT,
                        CreatedAt TEXT NOT NULL,
                        UpdatedAt TEXT NOT NULL
                    );

                    CREATE TABLE IF NOT EXISTS History (
                        Id TEXT PRIMARY KEY,
                        QueryText TEXT NOT NULL,
                        ServerName TEXT,
                        DatabaseName TEXT,
                        ExecutedAt TEXT NOT NULL,
                        DurationMs INTEGER,
                        RowCount INTEGER,
                        Status TEXT NOT NULL,
                        ErrorMessage TEXT
                    );

                    CREATE TABLE IF NOT EXISTS OeSettings (
                        Key TEXT PRIMARY KEY,
                        Value TEXT NOT NULL
                    );

                    CREATE TABLE IF NOT EXISTS OeColorRules (
                        Id TEXT PRIMARY KEY,
                        Pattern TEXT NOT NULL,
                        Color TEXT NOT NULL,
                        IsBold INTEGER NOT NULL DEFAULT 0,
                        SortOrder INTEGER NOT NULL DEFAULT 0
                    );
                ";
                cmd.ExecuteNonQuery();
            }
        }

        public static SqliteConnection CreateConnection()
        {
            var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            return conn;
        }
    }
}
