using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using DataEventManager.Core.Database;
using DataEventManager.Events.Entities;

namespace DataEventManager.Events.Repositories
{
    public class EventRepository
    {
        public List<DemEvent> GetAll()
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                return conn.Query<DemEvent>("SELECT * FROM Events ORDER BY SortOrder, Name").ToList();
            }
        }

        public DemEvent GetById(string id)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                return conn.QueryFirstOrDefault<DemEvent>("SELECT * FROM Events WHERE Id = @Id", new { Id = id });
            }
        }

        public void Insert(DemEvent evt)
        {
            evt.CreatedAt = DateTime.UtcNow.ToString("o");
            evt.UpdatedAt = evt.CreatedAt;

            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute(@"
                    INSERT INTO Events (Id, Name, Query, ConnectionFilter, SortOrder, Category, Description, CreatedAt, UpdatedAt)
                    VALUES (@Id, @Name, @Query, @ConnectionFilter, @SortOrder, @Category, @Description, @CreatedAt, @UpdatedAt)",
                    evt);
            }
        }

        public void Update(DemEvent evt)
        {
            evt.UpdatedAt = DateTime.UtcNow.ToString("o");

            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute(@"
                    UPDATE Events SET
                        Name = @Name,
                        Query = @Query,
                        ConnectionFilter = @ConnectionFilter,
                        SortOrder = @SortOrder,
                        Category = @Category,
                        Description = @Description,
                        UpdatedAt = @UpdatedAt
                    WHERE Id = @Id",
                    evt);
            }
        }

        public void Delete(string id)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute("DELETE FROM Events WHERE Id = @Id", new { Id = id });
            }
        }

        public DemEvent Clone(string id)
        {
            var source = GetById(id);
            if (source == null) return null;

            var clone = new DemEvent
            {
                Name = source.Name + " (copy)",
                Query = source.Query,
                ConnectionFilter = source.ConnectionFilter,
                SortOrder = source.SortOrder + 1,
                Category = source.Category,
                Description = source.Description
            };

            Insert(clone);
            return clone;
        }
    }
}
