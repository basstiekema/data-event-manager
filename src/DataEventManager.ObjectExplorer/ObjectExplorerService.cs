using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using DataEventManager.ObjectExplorer.Repositories;
using Microsoft.SqlServer.Management.UI.VSIntegration.ObjectExplorer;

namespace DataEventManager.ObjectExplorer
{
    public class ObjectExplorerService
    {
        private static readonly string LogFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DataEventManager", "debug.log");

        private TreeView _treeView;
        private readonly NodeHider _hider;
        private readonly NodeColorizer _colorizer;
        private TreeViewColorHook _colorHook;
        private Timer _retryTimer;
        private IServiceProvider _package;
        private int _retryCount;

        public bool IsInitialized => _treeView != null;

        public ObjectExplorerService(OeSettingsRepository settingsRepo)
        {
            _hider = new NodeHider(settingsRepo);
            _colorizer = new NodeColorizer(settingsRepo);
        }

        public void Initialize(IServiceProvider package)
        {
            _package = package;
            _retryCount = 0;

            if (!TryHookTreeView())
            {
                Log("OE: TreeView not available yet, starting retry timer");
                _retryTimer = new Timer { Interval = 2000 };
                _retryTimer.Tick += OnRetryTick;
                _retryTimer.Start();
            }
        }

        private void OnRetryTick(object sender, EventArgs e)
        {
            _retryCount++;

            if (TryHookTreeView() || _retryCount >= 30)
            {
                _retryTimer.Stop();
                _retryTimer.Dispose();
                _retryTimer = null;

                if (!IsInitialized)
                {
                    Log("OE: Gave up after 30 retries (60 seconds)");
                }
            }
        }

        private bool TryHookTreeView()
        {
            try
            {
                object oeService = _package.GetService(typeof(IObjectExplorerService));

                if (oeService == null)
                {
                    oeService = GetGlobalService(typeof(IObjectExplorerService));
                }

                if (oeService == null) return false;

                var oeType = oeService.GetType();
                var treeProp = oeType.GetProperty("Tree",
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                if (treeProp == null) return false;

                _treeView = treeProp.GetValue(oeService, null) as TreeView;
                if (_treeView == null) return false;

                _treeView.AfterExpand += OnAfterExpand;

                // Hook native custom draw for reliable coloring + bold
                _colorHook = new TreeViewColorHook(_treeView);
                _colorHook.SetColorMap(_colorizer.GetColorMap());
                _colorHook.SetBoldSet(_colorizer.GetBoldSet());
                _colorHook.SetColorRules(_colorizer.GetColorRules());

                Log("OE: Successfully hooked TreeView + ColorHook");
                return true;
            }
            catch (Exception ex)
            {
                Log($"OE: TryHookTreeView error: {ex.GetType().Name}: {ex.Message}");
                return false;
            }
        }

        private static object GetGlobalService(Type serviceType)
        {
            try
            {
                var packageType = typeof(Microsoft.VisualStudio.Shell.Package);
                var method = packageType.GetMethod("GetGlobalService",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                return method?.Invoke(null, new object[] { serviceType });
            }
            catch
            {
                return null;
            }
        }

        public void ReloadSettings()
        {
            _hider.ReloadSettings();
            _colorizer.ReloadSettings();
            _colorHook?.SetColorMap(_colorizer.GetColorMap());
            _colorHook?.SetBoldSet(_colorizer.GetBoldSet());
            _colorHook?.SetColorRules(_colorizer.GetColorRules());
        }

        private void OnAfterExpand(object sender, TreeViewEventArgs e)
        {
            try
            {
                var node = e.Node;
                if (node == null || node.Nodes.Count == 0) return;

                if (IsDatabaseNode(node) || IsUnderDatabaseNode(node))
                {
                    _hider.ProcessChildren(node);
                }
            }
            catch (Exception ex)
            {
                Log($"OE: AfterExpand error: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private bool IsDatabaseNode(TreeNode node)
        {
            foreach (TreeNode child in node.Nodes)
            {
                var t = child.Text;
                if (t == "Tables" || t == "Views" || t == "Programmability")
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsUnderDatabaseNode(TreeNode node)
        {
            // Walk up the tree to check if any ancestor is a database node
            var current = node.Parent;
            while (current != null)
            {
                if (IsDatabaseNode(current)) return true;
                current = current.Parent;
            }
            return false;
        }

        private void Log(string message)
        {
            try { File.AppendAllText(LogFile, message + "\n"); } catch { }
        }
    }
}
