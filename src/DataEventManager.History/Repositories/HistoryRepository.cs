using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using DataEventManager.Core.Database;
using DataEventManager.History.Entities;

namespace DataEventManager.History.Repositories
{
    public class HistoryRepository
    {
        public List<HistoryEntry> GetRecent(int limit = 500)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                return conn.Query<HistoryEntry>(
                    "SELECT * FROM History ORDER BY ExecutedAt DESC LIMIT @Limit",
                    new { Limit = limit }).ToList();
            }
        }

        public List<HistoryEntry> Search(string searchText, int limit = 500)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                return conn.Query<HistoryEntry>(@"
                    SELECT * FROM History
                    WHERE QueryText LIKE @Search
                       OR ServerName LIKE @Search
                       OR DatabaseName LIKE @Search
                    ORDER BY ExecutedAt DESC
                    LIMIT @Limit",
                    new { Search = $"%{searchText}%", Limit = limit }).ToList();
            }
        }

        public void Insert(HistoryEntry entry)
        {
            entry.ExecutedAt = DateTime.UtcNow.ToString("o");

            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute(@"
                    INSERT INTO History (Id, QueryText, ServerName, DatabaseName, ExecutedAt, DurationMs, RowCount, Status, ErrorMessage)
                    VALUES (@Id, @QueryText, @ServerName, @DatabaseName, @ExecutedAt, @DurationMs, @RowCount, @Status, @ErrorMessage)",
                    entry);
            }
        }

        public void Delete(string id)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute("DELETE FROM History WHERE Id = @Id", new { Id = id });
            }
        }

        public void ClearAll()
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute("DELETE FROM History");
            }
        }
    }
}
