using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using DataEventManager.ObjectExplorer.Repositories;

namespace DataEventManager.ObjectExplorer
{
    public class NodeColorizer
    {
        private static readonly string LogFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DataEventManager", "debug.log");

        private readonly OeSettingsRepository _repo;
        private Dictionary<string, Color> _colorMap;
        private HashSet<string> _boldFolders;
        private List<ColorRule> _colorRules;

        public NodeColorizer(OeSettingsRepository repo)
        {
            _repo = repo;
            ReloadSettings();
        }

        public void ReloadSettings()
        {
            _colorMap = _repo.GetFolderColors();
            _boldFolders = _repo.GetBoldFolders();
            _colorRules = _repo.GetColorRules();
            Log($"OE Color: Loaded {_colorMap.Count} colors, {_boldFolders.Count} bold, {_colorRules.Count} rules");
        }

        public Dictionary<string, Color> GetColorMap()
        {
            return new Dictionary<string, Color>(_colorMap, StringComparer.OrdinalIgnoreCase);
        }

        public HashSet<string> GetBoldSet()
        {
            return new HashSet<string>(_boldFolders, StringComparer.OrdinalIgnoreCase);
        }

        public List<ColorRule> GetColorRules()
        {
            return new List<ColorRule>(_colorRules);
        }

        private void Log(string message)
        {
            try { File.AppendAllText(LogFile, message + "\n"); } catch { }
        }
    }
}
