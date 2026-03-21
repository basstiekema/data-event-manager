using System;

namespace DataEventManager.Events.Entities
{
    public class DemEvent
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "New Event";
        public string Query { get; set; } = "";
        public string ConnectionFilter { get; set; }
        public int SortOrder { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string CreatedAt { get; set; } = DateTime.UtcNow.ToString("o");
        public string UpdatedAt { get; set; } = DateTime.UtcNow.ToString("o");
    }
}
