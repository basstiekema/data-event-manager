using System;

namespace DataEventManager.History.Entities
{
    public class HistoryEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string QueryText { get; set; } = "";
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public string ExecutedAt { get; set; } = DateTime.UtcNow.ToString("o");
        public long? DurationMs { get; set; }
        public int? RowCount { get; set; }
        public string Status { get; set; } = "Executed";
        public string ErrorMessage { get; set; }

        public string QueryPreview =>
            QueryText?.Length > 120 ? QueryText.Substring(0, 120) + "..." : QueryText;

        public string ExecutedAtLocal =>
            DateTime.TryParse(ExecutedAt, out var dt)
                ? dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                : ExecutedAt;

        public string DurationDisplay =>
            DurationMs.HasValue ? $"{DurationMs}ms" : "";
    }
}
