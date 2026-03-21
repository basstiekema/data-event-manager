using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Dapper;
using DataEventManager.Core.Database;

namespace DataEventManager.ObjectExplorer.Repositories
{
    public class OeSettingsRepository
    {
        private const string HiddenFoldersKey = "hidden_folders";
        private const string FolderColorsKeyPrefix = "color_";
        private const string BoldFoldersKey = "bold_folders";

        public List<string> GetHiddenFolders()
        {
            var value = GetSetting(HiddenFoldersKey);
            if (string.IsNullOrEmpty(value)) return new List<string>();
            return value.Split('|').Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        }

        public void SaveHiddenFolders(IEnumerable<string> folders)
        {
            SetSetting(HiddenFoldersKey, string.Join("|", folders));
        }

        public Dictionary<string, Color> GetFolderColors()
        {
            var result = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);
            using (var conn = SqliteDb.CreateConnection())
            {
                var rows = conn.Query<(string Key, string Value)>(
                    "SELECT Key, Value FROM OeSettings WHERE Key LIKE @Prefix",
                    new { Prefix = FolderColorsKeyPrefix + "%" });

                foreach (var row in rows)
                {
                    var folderName = row.Key.Substring(FolderColorsKeyPrefix.Length);
                    try
                    {
                        var color = ColorTranslator.FromHtml(row.Value);
                        result[folderName] = color;
                    }
                    catch { }
                }
            }
            return result;
        }

        public void SaveFolderColor(string folderName, Color color)
        {
            SetSetting(FolderColorsKeyPrefix + folderName, ColorTranslator.ToHtml(color));
        }

        public void RemoveFolderColor(string folderName)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute("DELETE FROM OeSettings WHERE Key = @Key",
                    new { Key = FolderColorsKeyPrefix + folderName });
            }
        }

        public HashSet<string> GetBoldFolders()
        {
            var value = GetSetting(BoldFoldersKey);
            if (string.IsNullOrEmpty(value)) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return new HashSet<string>(
                value.Split('|').Where(s => !string.IsNullOrWhiteSpace(s)),
                StringComparer.OrdinalIgnoreCase);
        }

        public void SaveBoldFolders(IEnumerable<string> folders)
        {
            SetSetting(BoldFoldersKey, string.Join("|", folders));
        }

        // --- Color Rules ---

        public List<ColorRule> GetColorRules()
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                return conn.Query<ColorRule>(
                    "SELECT Id, Pattern, Color, IsBold, SortOrder FROM OeColorRules ORDER BY SortOrder")
                    .ToList();
            }
        }

        public void SaveColorRule(ColorRule rule)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute(@"
                    INSERT INTO OeColorRules (Id, Pattern, Color, IsBold, SortOrder)
                    VALUES (@Id, @Pattern, @Color, @IsBold, @SortOrder)
                    ON CONFLICT(Id) DO UPDATE SET
                        Pattern = @Pattern, Color = @Color,
                        IsBold = @IsBold, SortOrder = @SortOrder",
                    rule);
            }
        }

        public void DeleteColorRule(string id)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute("DELETE FROM OeColorRules WHERE Id = @Id", new { Id = id });
            }
        }

        public void SaveAllColorRules(IEnumerable<ColorRule> rules)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute("DELETE FROM OeColorRules");
                var order = 0;
                foreach (var rule in rules)
                {
                    if (string.IsNullOrWhiteSpace(rule.Pattern)) continue;
                    rule.SortOrder = order++;
                    if (string.IsNullOrEmpty(rule.Id)) rule.Id = Guid.NewGuid().ToString();
                    conn.Execute(@"
                        INSERT INTO OeColorRules (Id, Pattern, Color, IsBold, SortOrder)
                        VALUES (@Id, @Pattern, @Color, @IsBold, @SortOrder)", rule);
                }
            }
        }

        private string GetSetting(string key)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                return conn.QueryFirstOrDefault<string>(
                    "SELECT Value FROM OeSettings WHERE Key = @Key",
                    new { Key = key });
            }
        }

        private void SetSetting(string key, string value)
        {
            using (var conn = SqliteDb.CreateConnection())
            {
                conn.Execute(@"
                    INSERT INTO OeSettings (Key, Value) VALUES (@Key, @Value)
                    ON CONFLICT(Key) DO UPDATE SET Value = @Value",
                    new { Key = key, Value = value });
            }
        }
    }
}
