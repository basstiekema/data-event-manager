using System;

namespace DataEventManager.ObjectExplorer
{
    public class ColorRule
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Pattern { get; set; } = "";
        public string Color { get; set; } = "#808080";
        public bool IsBold { get; set; }
        public int SortOrder { get; set; }

        /// <summary>
        /// Matches node text against pattern using SQL LIKE-style wildcards.
        /// % = any characters. Case-insensitive.
        /// </summary>
        public bool Matches(string text)
        {
            if (string.IsNullOrEmpty(Pattern) || string.IsNullOrEmpty(text))
                return false;

            var pattern = Pattern.Trim();
            var compare = text;

            bool startsWithWild = pattern.StartsWith("%");
            bool endsWithWild = pattern.EndsWith("%");

            var core = pattern.Trim('%');
            if (string.IsNullOrEmpty(core)) return false;

            if (startsWithWild && endsWithWild)
                return compare.IndexOf(core, StringComparison.OrdinalIgnoreCase) >= 0;

            if (startsWithWild)
                return compare.EndsWith(core, StringComparison.OrdinalIgnoreCase);

            if (endsWithWild)
                return compare.StartsWith(core, StringComparison.OrdinalIgnoreCase);

            return compare.Equals(core, StringComparison.OrdinalIgnoreCase);
        }
    }
}
