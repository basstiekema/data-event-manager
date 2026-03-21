using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DataEventManager.ObjectExplorer.Repositories;

namespace DataEventManager.ObjectExplorer.UI
{
    public partial class OeSettingsControl : UserControl
    {
        private readonly OeSettingsRepository _repo = new OeSettingsRepository();
        private Action _onSettingsChanged;
        private List<FolderColorItem> _colorItems;
        private List<HiddenFolderItem> _folderTree;
        private ObservableCollection<ColorRuleItem> _ruleItems;

        public OeSettingsControl()
        {
            InitializeComponent();
            LoadSettings();
        }

        public void SetReloadCallback(Action onSettingsChanged)
        {
            _onSettingsChanged = onSettingsChanged;
        }

        private void LoadSettings()
        {
            LoadHiddenFolders();
            LoadColors();
            LoadRules();
        }

        private void LoadHiddenFolders()
        {
            var hidden = _repo.GetHiddenFolders();
            var useDefaults = hidden.Count == 0;
            var hiddenSet = useDefaults
                ? NodeHider.DefaultHidden
                : new HashSet<string>(hidden, StringComparer.OrdinalIgnoreCase);

            _folderTree = BuildFolderTree(hiddenSet);
            HiddenFoldersTree.ItemsSource = _folderTree;

            // Expand all items
            HiddenFoldersTree.Loaded += (s, e) => ExpandAllTreeItems(HiddenFoldersTree);
        }

        private List<HiddenFolderItem> BuildFolderTree(HashSet<string> hiddenSet)
        {
            var tree = new List<HiddenFolderItem>();

            // Database-level folders in SSMS order
            var dbFolders = new[]
            {
                ("Database Diagrams", "Database Diagrams"),
                ("Tables", "Tables"),
                ("Views", "Views"),
                ("External Resources", "External Resources"),
                ("Synonyms", "Synonyms"),
                ("Programmability", "Programmability"),
                ("Query Store", "Query Store"),
                ("Service Broker", "Service Broker"),
                ("Storage", "Storage"),
                ("Security", "Security"),
                ("Sequences", "Sequences"),
            };

            // Subfolders per parent
            var subfolders = new Dictionary<string, (string name, string display)[]>
            {
                ["Tables"] = new[]
                {
                    ("System Tables", "System Tables"),
                    ("FileTables", "FileTables"),
                    ("External Tables", "External Tables"),
                    ("Graph Tables", "Graph Tables"),
                    ("Dropped Ledger Tables", "Dropped Ledger Tables"),
                },
                ["Views"] = new[]
                {
                    ("System Views", "System Views"),
                    ("Dropped Ledger Views", "Dropped Ledger Views"),
                },
                ["Programmability"] = new[]
                {
                    ("Stored Procedures", "Stored Procedures"),
                    ("Functions", "Functions"),
                    ("Database Triggers", "Database Triggers"),
                    ("Assemblies", "Assemblies"),
                    ("Types", "Types"),
                    ("Rules", "Rules"),
                    ("Defaults", "Defaults"),
                    ("Plan Guides", "Plan Guides"),
                },
                ["Security"] = new[]
                {
                    ("Users", "Users"),
                    ("Roles", "Roles"),
                    ("Schemas", "Schemas"),
                },
                ["Service Broker"] = new[]
                {
                    ("Message Types", "Message Types"),
                    ("Contracts", "Contracts"),
                    ("Queues", "Queues"),
                    ("Services", "Services"),
                    ("Remote Service Bindings", "Remote Service Bindings"),
                    ("Broker Priorities", "Broker Priorities"),
                },
            };

            foreach (var (name, display) in dbFolders)
            {
                var item = new HiddenFolderItem
                {
                    Name = name,
                    DisplayName = display,
                    IsHidden = hiddenSet.Contains(name),
                    Children = new List<HiddenFolderItem>()
                };

                if (subfolders.TryGetValue(name, out var children))
                {
                    foreach (var (childName, childDisplay) in children)
                    {
                        item.Children.Add(new HiddenFolderItem
                        {
                            Name = childName,
                            DisplayName = childDisplay,
                            IsHidden = hiddenSet.Contains(childName),
                            Children = new List<HiddenFolderItem>()
                        });
                    }
                }

                tree.Add(item);
            }

            return tree;
        }

        private void ExpandAllTreeItems(ItemsControl container)
        {
            if (container == null) return;

            foreach (var item in container.Items)
            {
                var treeItem = container.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
                if (treeItem != null)
                {
                    treeItem.IsExpanded = true;
                    ExpandAllTreeItems(treeItem);
                }
            }
        }

        private void LoadColors()
        {
            var savedColors = _repo.GetFolderColors();
            var boldFolders = _repo.GetBoldFolders();

            _colorItems = NodeHider.AllColorableFolders
                .Select(kvp => new FolderColorItem
                {
                    Name = kvp.Key,
                    DisplayName = kvp.Value,
                    AssignedColor = savedColors.ContainsKey(kvp.Key) ? savedColors[kvp.Key] : (System.Drawing.Color?)null,
                    IsBold = boldFolders.Contains(kvp.Key)
                })
                .ToList();

            ColorsGrid.ItemsSource = _colorItems;
        }

        private void OnColorSwatchClick(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            if (border == null) return;

            var item = border.DataContext as FolderColorItem;
            if (item == null) return;

            using (var dialog = new System.Windows.Forms.ColorDialog())
            {
                if (item.AssignedColor.HasValue)
                {
                    dialog.Color = item.AssignedColor.Value;
                }

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    item.AssignedColor = dialog.Color;
                    ColorsGrid.ItemsSource = null;
                    ColorsGrid.ItemsSource = _colorItems;
                }
            }
        }

        private void OnClearColorClick(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            var item = button.DataContext as FolderColorItem;
            if (item == null) return;

            item.AssignedColor = null;
            ColorsGrid.ItemsSource = null;
            ColorsGrid.ItemsSource = _colorItems;
        }

        private void LoadRules()
        {
            var rules = _repo.GetColorRules();
            _ruleItems = new ObservableCollection<ColorRuleItem>(
                rules.Select(r =>
                {
                    System.Drawing.Color color;
                    try { color = ColorTranslator.FromHtml(r.Color); }
                    catch { color = System.Drawing.Color.Gray; }

                    return new ColorRuleItem
                    {
                        Id = r.Id,
                        Pattern = r.Pattern,
                        AssignedColor = color,
                        IsBold = r.IsBold
                    };
                }));

            RulesGrid.ItemsSource = _ruleItems;
        }

        private void OnRuleColorSwatchClick(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            if (border == null) return;

            var item = border.DataContext as ColorRuleItem;
            if (item == null) return;

            using (var dialog = new System.Windows.Forms.ColorDialog())
            {
                dialog.Color = item.AssignedColor;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    item.AssignedColor = dialog.Color;
                    RulesGrid.ItemsSource = null;
                    RulesGrid.ItemsSource = _ruleItems;
                }
            }
        }

        private void OnDeleteRuleClick(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;

            var item = button.DataContext as ColorRuleItem;
            if (item == null) return;

            _ruleItems.Remove(item);
        }

        private void OnAddRuleClick(object sender, RoutedEventArgs e)
        {
            _ruleItems.Add(new ColorRuleItem
            {
                Pattern = "%example%",
                AssignedColor = System.Drawing.Color.Gray,
                IsBold = false
            });
        }

        private void OnApplyClick(object sender, RoutedEventArgs e)
        {
            // Save hidden folders (collect from tree)
            var hidden = new List<string>();
            CollectHiddenFolders(_folderTree, hidden);
            _repo.SaveHiddenFolders(hidden);

            // Save colors
            foreach (var item in _colorItems)
            {
                if (item.AssignedColor.HasValue)
                {
                    _repo.SaveFolderColor(item.Name, item.AssignedColor.Value);
                }
                else
                {
                    _repo.RemoveFolderColor(item.Name);
                }
            }

            // Save bold
            var boldFolders = _colorItems.Where(i => i.IsBold).Select(i => i.Name);
            _repo.SaveBoldFolders(boldFolders);

            // Save color rules
            var rules = _ruleItems.Select(r => new ColorRule
            {
                Id = r.Id,
                Pattern = r.Pattern,
                Color = $"#{r.AssignedColor.R:X2}{r.AssignedColor.G:X2}{r.AssignedColor.B:X2}",
                IsBold = r.IsBold
            });
            _repo.SaveAllColorRules(rules);

            _onSettingsChanged?.Invoke();

            MessageBox.Show(
                "Settings saved. Collapse and expand database folders to see changes.",
                "Settings Applied",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void CollectHiddenFolders(List<HiddenFolderItem> items, List<string> result)
        {
            foreach (var item in items)
            {
                if (item.IsHidden)
                {
                    result.Add(item.Name);
                }
                if (item.Children != null && item.Children.Count > 0)
                {
                    CollectHiddenFolders(item.Children, result);
                }
            }
        }
    }

    public class HiddenFolderItem : INotifyPropertyChanged
    {
        private bool _isHidden;

        public string Name { get; set; }
        public string DisplayName { get; set; }
        public List<HiddenFolderItem> Children { get; set; }

        public bool IsHidden
        {
            get => _isHidden;
            set
            {
                if (_isHidden != value)
                {
                    _isHidden = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsHidden)));
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class ColorRuleItem : INotifyPropertyChanged
    {
        private string _pattern;
        private bool _isBold;
        private System.Drawing.Color _assignedColor;

        public string Id { get; set; }
        public string Pattern
        {
            get => _pattern;
            set
            {
                _pattern = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Pattern)));
            }
        }

        public System.Drawing.Color AssignedColor
        {
            get => _assignedColor;
            set
            {
                _assignedColor = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AssignedColor)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ColorBrush)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ColorHex)));
            }
        }

        public bool IsBold
        {
            get => _isBold;
            set
            {
                if (_isBold != value)
                {
                    _isBold = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBold)));
                }
            }
        }

        public SolidColorBrush ColorBrush =>
            new SolidColorBrush(System.Windows.Media.Color.FromRgb(
                AssignedColor.R, AssignedColor.G, AssignedColor.B));

        public string ColorHex =>
            $"#{AssignedColor.R:X2}{AssignedColor.G:X2}{AssignedColor.B:X2}";

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class FolderColorItem : INotifyPropertyChanged
    {
        private bool _isBold;
        private System.Drawing.Color? _assignedColor;

        public string Name { get; set; }
        public string DisplayName { get; set; }

        public System.Drawing.Color? AssignedColor
        {
            get => _assignedColor;
            set
            {
                _assignedColor = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AssignedColor)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ColorBrush)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ColorHex)));
            }
        }

        public bool IsBold
        {
            get => _isBold;
            set
            {
                if (_isBold != value)
                {
                    _isBold = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBold)));
                }
            }
        }

        public SolidColorBrush ColorBrush => AssignedColor.HasValue
            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(
                AssignedColor.Value.R, AssignedColor.Value.G, AssignedColor.Value.B))
            : new SolidColorBrush(Colors.Transparent);

        public string ColorHex => AssignedColor.HasValue
            ? $"#{AssignedColor.Value.R:X2}{AssignedColor.Value.G:X2}{AssignedColor.Value.B:X2}"
            : "";

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
