using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DataEventManager.ObjectExplorer.Repositories;
using Microsoft.SqlServer.Management.UI.VSIntegration.ObjectExplorer;

namespace DataEventManager.ObjectExplorer
{
    public class NodeHider
    {
        private static readonly string LogFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DataEventManager", "debug.log");

        private readonly OeSettingsRepository _repo;
        private HashSet<string> _hiddenFolders;

        // All database-level folders (InvariantName -> Display label)
        public static readonly Dictionary<string, string> AvailableFolders = new Dictionary<string, string>
        {
            { "Tables", "Tables" },
            { "Views", "Views" },
            { "Synonyms", "Synonyms" },
            { "Programmability", "Programmability" },
            { "Service Broker", "Service Broker" },
            { "Storage", "Storage" },
            { "External Resources", "External Resources" },
            { "Security", "Security (Database)" },
            { "Database Triggers", "Database Triggers" },
            { "Assemblies", "Assemblies" },
            { "Types", "Types" },
            { "Rules", "Rules" },
            { "Defaults", "Defaults" },
            { "Plan Guides", "Plan Guides" },
            { "Sequences", "Sequences" },
            { "Database Diagrams", "Database Diagrams" }
        };

        // Folders inside Programmability
        public static readonly Dictionary<string, string> ProgrammabilityFolders = new Dictionary<string, string>
        {
            { "Stored Procedures", "Stored Procedures" },
            { "Functions", "Functions" },
            { "Database Triggers", "Database Triggers (Programmability)" },
            { "Assemblies", "Assemblies (Programmability)" },
            { "Types", "Types (Programmability)" },
            { "Rules", "Rules (Programmability)" },
            { "Defaults", "Defaults (Programmability)" }
        };

        // Combined list for color/bold assignment
        public static readonly Dictionary<string, string> AllColorableFolders = new Dictionary<string, string>
        {
            { "Database Diagrams", "Database Diagrams" },
            { "Tables", "Tables" },
            { "System Tables", "System Tables" },
            { "FileTables", "FileTables" },
            { "External Tables", "External Tables" },
            { "Graph Tables", "Graph Tables" },
            { "Views", "Views" },
            { "System Views", "System Views" },
            { "External Resources", "External Resources" },
            { "Synonyms", "Synonyms" },
            { "Programmability", "Programmability" },
            { "Stored Procedures", "Stored Procedures" },
            { "Functions", "Functions" },
            { "Database Triggers", "Database Triggers" },
            { "Assemblies", "Assemblies" },
            { "Types", "Types" },
            { "Rules", "Rules" },
            { "Defaults", "Defaults" },
            { "Service Broker", "Service Broker" },
            { "Storage", "Storage" },
            { "Security", "Security" },
            { "Sequences", "Sequences" },
        };

        public static readonly HashSet<string> DefaultHidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Service Broker",
            "Storage",
            "External Resources"
        };

        public NodeHider(OeSettingsRepository repo)
        {
            _repo = repo;
            ReloadSettings();
        }

        public void ReloadSettings()
        {
            var saved = _repo.GetHiddenFolders();
            _hiddenFolders = saved.Count > 0
                ? new HashSet<string>(saved, StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(DefaultHidden, StringComparer.OrdinalIgnoreCase);
            Log($"OE Hider: Loaded {_hiddenFolders.Count} hidden folders: {string.Join(", ", _hiddenFolders)}");
        }

        public void ProcessChildren(TreeNode parentNode)
        {
            if (_hiddenFolders.Count == 0) return;

            var before = parentNode.Nodes.Count;
            var removed = 0;

            // Log all children for debugging
            Log($"OE Hider: Processing {before} children of '{parentNode.Text}':");
            for (int i = 0; i < parentNode.Nodes.Count; i++)
            {
                var child = parentNode.Nodes[i];
                var invariantName = GetInvariantName(child);
                Log($"OE Hider:   [{i}] Text='{child.Text}' InvariantName='{invariantName}' Type={child.GetType().Name}");
            }

            // Iterate backwards to safely remove nodes
            // Match on Text (display name) since that's what users configure in settings
            for (int i = parentNode.Nodes.Count - 1; i >= 0; i--)
            {
                var child = parentNode.Nodes[i];
                var text = child.Text;

                if (_hiddenFolders.Contains(text))
                {
                    Log($"OE Hider: REMOVING '{text}' at index {i}");
                    try
                    {
                        parentNode.Nodes.RemoveAt(i);
                        removed++;
                    }
                    catch (Exception ex)
                    {
                        Log($"OE Hider: Remove failed: {ex.GetType().Name}: {ex.Message}");
                    }
                }
            }

            Log($"OE Hider: Done. Before={before} Removed={removed} After={parentNode.Nodes.Count}");
        }

        private string GetInvariantName(TreeNode node)
        {
            try
            {
                var serviceProvider = node as IServiceProvider;
                if (serviceProvider == null) return null;

                var nodeInfo = serviceProvider.GetService(typeof(INodeInformation)) as INodeInformation;
                return nodeInfo?.InvariantName;
            }
            catch
            {
                return null;
            }
        }

        private void Log(string message)
        {
            try { File.AppendAllText(LogFile, message + "\n"); } catch { }
        }
    }
}
