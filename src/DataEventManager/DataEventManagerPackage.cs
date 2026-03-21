using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using DataEventManager.Core.Database;
using DataEventManager.Core.Ssms;
using DataEventManager.ObjectExplorer;
using DataEventManager.ObjectExplorer.Repositories;
using DataEventManager.ObjectExplorer.UI;
using Task = System.Threading.Tasks.Task;
using IConnectionPointContainer = System.Runtime.InteropServices.ComTypes.IConnectionPointContainer;
using IEnumConnectionPoints = System.Runtime.InteropServices.ComTypes.IEnumConnectionPoints;

namespace DataEventManager
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("DataEventManager", "Query event manager for data warehouses", "0.1.0")]
    [ProvideAutoLoad(UIContextGuids80.NoSolution, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideToolWindow(typeof(EventManagerWindow), Style = VsDockStyle.Tabbed,
        Window = ToolWindowGuids80.ServerExplorer)]
    [ProvideToolWindow(typeof(HistoryWindow), Style = VsDockStyle.Tabbed,
        Window = ToolWindowGuids80.ServerExplorer)]
    [ProvideToolWindow(typeof(OeSettingsWindow), Style = VsDockStyle.Tabbed,
        Window = ToolWindowGuids80.ServerExplorer)]
    [Guid(PackageGuidString)]
    public sealed class DataEventManagerPackage : AsyncPackage
    {
        public const string PackageGuidString = "a0b1c2d3-e4f5-6789-abcd-ef0123456789";

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        private static readonly string LogFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DataEventManager", "debug.log");
        private static readonly string ExtensionDirectory = GetExtensionDirectory();

        private delegate void ClickDelegate(object ctrl, ref bool cancelDefault);

        private DTE2 _dte;
        private SsmsInterop _ssms;
        private ObjectExplorerService _oeService;
        private readonly List<Delegate> _menuDelegates = new List<Delegate>();

        static DataEventManagerPackage()
        {
            try
            {
                var logDir = Path.GetDirectoryName(LogFile);
                if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
                File.AppendAllText(LogFile, $"\n=== {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===\n");
                File.AppendAllText(LogFile, $"ExtensionDirectory: {ExtensionDirectory}\n");
            }
            catch { }

            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;

            // Pre-load native e_sqlite3.dll - SSMS doesn't probe extension subdirectories
            if (ExtensionDirectory != null)
            {
                try
                {
                    var arch = IntPtr.Size == 8 ? "win-x64" : "win-x86";
                    var nativePath = Path.Combine(ExtensionDirectory, "runtimes", arch, "native", "e_sqlite3.dll");
                    if (File.Exists(nativePath))
                    {
                        LoadLibrary(nativePath);
                        File.AppendAllText(LogFile, $"Native loaded: {nativePath}\n");
                    }
                    else
                    {
                        File.AppendAllText(LogFile, $"Native NOT FOUND: {nativePath}\n");
                    }
                }
                catch (Exception ex)
                {
                    try { File.AppendAllText(LogFile, $"Native load error: {ex.Message}\n"); } catch { }
                }
            }
        }

        private static string GetExtensionDirectory()
        {
            try
            {
                var assembly = typeof(DataEventManagerPackage).Assembly;
                var codeBase = assembly.CodeBase;
                if (!string.IsNullOrEmpty(codeBase))
                {
                    return Path.GetDirectoryName(new Uri(codeBase).LocalPath);
                }
                return Path.GetDirectoryName(assembly.Location);
            }
            catch
            {
                return null;
            }
        }

        private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
        {
            if (ExtensionDirectory == null) return null;

            try
            {
                var assemblyName = new AssemblyName(args.Name).Name;
                var assemblyPath = Path.Combine(ExtensionDirectory, assemblyName + ".dll");
                var exists = File.Exists(assemblyPath);

                try { File.AppendAllText(LogFile, $"Resolve: {assemblyName} | Path: {assemblyPath} | Exists: {exists}\n"); } catch { }

                if (exists)
                {
                    var loaded = Assembly.LoadFrom(assemblyPath);
                    try { File.AppendAllText(LogFile, $"  Loaded: {loaded.FullName} from {loaded.Location}\n"); } catch { }
                    return loaded;
                }
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(LogFile, $"  ERROR: {ex.GetType().Name}: {ex.Message}\n"); } catch { }
            }

            return null;
        }

        protected override async Task InitializeAsync(
            CancellationToken cancellationToken,
            IProgress<ServiceProgressData> progress)
        {
            await base.InitializeAsync(cancellationToken, progress);
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            _dte = await GetServiceAsync(typeof(DTE)) as DTE2
                ?? throw new InvalidOperationException("Could not obtain DTE2 service");
            _ssms = new SsmsInterop(_dte);

            SqliteDb.Initialize();
            InitializeObjectExplorer();

            try
            {
                SetupMenu();
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(LogFile, $"SetupMenu error: {ex}\n"); } catch { }
            }
        }

        private void SetupMenu()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            // Use dynamic for menu creation (_Marshaler supports property access and method calls)
            dynamic commandBars = _dte.CommandBars;
            dynamic menuBar = commandBars["MenuBar"];

            dynamic popup = menuBar.Controls.Add(
                10 /* msoControlPopup */, Type.Missing, Type.Missing,
                Type.Missing, true);
            popup.Caption = "DataEventManager";

            AddMenuButton(popup, "Event Manager", new Action(ShowEventManager));
            AddMenuButton(popup, "Execution History", new Action(ShowHistory));
            AddMenuButton(popup, "Object Explorer Settings", new Action(ShowOeSettings));
        }

        private void AddMenuButton(dynamic parent, string caption, Action onClick)
        {
            dynamic btn = parent.Controls.Add(
                1 /* msoControlButton */, Type.Missing, Type.Missing,
                Type.Missing, true);
            btn.Caption = caption;

            try
            {
                // The _Marshaler has a Click event expecting the v18 _CommandBarButtonEvents_ClickEventHandler.
                // Our compile-time reference is v8 (different assembly = different type for .NET).
                // Use reflection + IL emit to create a delegate of the correct runtime type.
                object btnObj = (object)btn;
                var clickEvent = btnObj.GetType().GetEvent("Click");
                if (clickEvent == null) return;

                var delegateType = clickEvent.EventHandlerType;
                var invokeMethod = delegateType.GetMethod("Invoke");
                var paramInfos = invokeMethod.GetParameters();

                // Build parameter types: [Action (bound target), ...event params]
                var dmParamTypes = new Type[paramInfos.Length + 1];
                dmParamTypes[0] = typeof(Action);
                for (int i = 0; i < paramInfos.Length; i++)
                    dmParamTypes[i + 1] = paramInfos[i].ParameterType;

                // Create DynamicMethod that calls Action.Invoke(), ignoring event params
                var dm = new DynamicMethod("OnClick_" + caption.Replace(" ", ""),
                    typeof(void), dmParamTypes, typeof(DataEventManagerPackage).Module, true);
                var il = dm.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.EmitCall(OpCodes.Callvirt, typeof(Action).GetMethod("Invoke"), null);
                il.Emit(OpCodes.Ret);

                // Create delegate with onClick bound as first arg (target)
                var handler = dm.CreateDelegate(delegateType, onClick);
                _menuDelegates.Add(handler);

                clickEvent.AddEventHandler(btnObj, handler);

                try { File.AppendAllText(LogFile, $"AddMenuButton '{caption}': hooked OK\n"); } catch { }
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(LogFile, $"AddMenuButton '{caption}' error: {ex}\n"); } catch { }
            }
        }

        private void ShowEventManager()
        {
            _ = JoinableTaskFactory.RunAsync(async () =>
            {
                var window = await ShowToolWindowAsync(
                    typeof(EventManagerWindow), 0, true, DisposalToken);

                if (window is EventManagerWindow emWindow)
                {
                    emWindow.Control?.SetSsmsInterop(_ssms);
                }

                var frame = window?.Frame as IVsWindowFrame;
                frame?.Show();
            });
        }

        private void ShowHistory()
        {
            _ = JoinableTaskFactory.RunAsync(async () =>
            {
                var window = await ShowToolWindowAsync(
                    typeof(HistoryWindow), 0, true, DisposalToken);

                if (window is HistoryWindow histWindow)
                {
                    histWindow.Control?.SetSsmsInterop(_ssms);
                }

                var frame = window?.Frame as IVsWindowFrame;
                frame?.Show();
            });
        }

        private void InitializeObjectExplorer()
        {
            try
            {
                var settingsRepo = new OeSettingsRepository();
                _oeService = new ObjectExplorerService(settingsRepo);
                _oeService.Initialize(this);
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(LogFile, $"OE init error: {ex.Message}\n"); } catch { }
            }
        }

        private void ShowOeSettings()
        {
            _ = JoinableTaskFactory.RunAsync(async () =>
            {
                var window = await ShowToolWindowAsync(
                    typeof(OeSettingsWindow), 0, true, DisposalToken);

                if (window is OeSettingsWindow oeWindow)
                {
                    oeWindow.SetReloadCallback(() => _oeService?.ReloadSettings());
                }

                // Force the window to be visible and focused
                var frame = window?.Frame as IVsWindowFrame;
                frame?.Show();
            });
        }
    }
}
