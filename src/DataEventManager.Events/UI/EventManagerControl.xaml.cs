using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DataEventManager.Core.Ssms;
using DataEventManager.Events.Entities;
using DataEventManager.Events.Repositories;
using DataEventManager.History.Repositories;

namespace DataEventManager.Events.UI
{
    public partial class EventManagerControl : UserControl
    {
        private static readonly string LogFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DataEventManager", "debug.log");

        private readonly EventRepository _repo = new EventRepository();
        private readonly HistoryRepository _historyRepo = new HistoryRepository();
        private SsmsInterop _ssms;
        private List<DemEvent> _allEvents = new List<DemEvent>();
        private DemEvent _selectedEvent;

        public EventManagerControl()
        {
            InitializeComponent();
            LoadEvents();
        }

        public void SetSsmsInterop(SsmsInterop ssms)
        {
            _ssms = ssms;
        }

        private void LoadEvents()
        {
            _allEvents = _repo.GetAll();
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            var filter = FilterBox?.Text?.Trim() ?? "";
            var filtered = string.IsNullOrEmpty(filter)
                ? _allEvents
                : _allEvents.Where(e =>
                    e.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (e.Category ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            EventList.ItemsSource = filtered;

            if (_selectedEvent != null)
            {
                EventList.SelectedItem = filtered.FirstOrDefault(e => e.Id == _selectedEvent.Id);
            }
        }

        private void UpdateButtonState()
        {
            var hasSelection = _selectedEvent != null;
            CloneBtn.IsEnabled = hasSelection;
            DeleteBtn.IsEnabled = hasSelection;
            SaveBtn.IsEnabled = hasSelection;
            ExecuteBtn.IsEnabled = hasSelection;
        }

        private void OnEventSelected(object sender, SelectionChangedEventArgs e)
        {
            _selectedEvent = EventList.SelectedItem as DemEvent;
            if (_selectedEvent != null)
            {
                EventNameBox.Text = _selectedEvent.Name;
                QueryBox.Text = _selectedEvent.Query ?? "";
            }
            else
            {
                EventNameBox.Text = "";
                QueryBox.Text = "";
            }
            UpdateButtonState();
        }

        private void OnEventDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_selectedEvent == null || _ssms == null) return;
            if (string.IsNullOrWhiteSpace(_selectedEvent.Query)) return;

            ExecuteEventQuery(_selectedEvent.Query, _selectedEvent.Name);
        }

        private void OnNewClick(object sender, RoutedEventArgs e)
        {
            var evt = new DemEvent
            {
                Name = "New Event",
                SortOrder = _allEvents.Count
            };
            _repo.Insert(evt);
            LoadEvents();

            EventList.SelectedItem = _allEvents.FirstOrDefault(x => x.Id == evt.Id);
            EventNameBox.Focus();
            EventNameBox.SelectAll();
        }

        private void OnCloneClick(object sender, RoutedEventArgs e)
        {
            if (_selectedEvent == null) return;
            var clone = _repo.Clone(_selectedEvent.Id);
            if (clone == null) return;

            LoadEvents();
            EventList.SelectedItem = _allEvents.FirstOrDefault(x => x.Id == clone.Id);
        }

        private void OnDeleteClick(object sender, RoutedEventArgs e)
        {
            if (_selectedEvent == null) return;

            var result = MessageBox.Show(
                $"Delete '{_selectedEvent.Name}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _repo.Delete(_selectedEvent.Id);
                _selectedEvent = null;
                EventNameBox.Text = "";
                QueryBox.Text = "";
                UpdateButtonState();
                LoadEvents();
            }
        }

        private void OnSaveClick(object sender, RoutedEventArgs e)
        {
            if (_selectedEvent == null) return;

            _selectedEvent.Name = EventNameBox.Text?.Trim();
            _selectedEvent.Query = QueryBox.Text;
            _repo.Update(_selectedEvent);

            var selectedId = _selectedEvent.Id;
            LoadEvents();
            EventList.SelectedItem = _allEvents.FirstOrDefault(x => x.Id == selectedId);

            StatusBar.Text = $"Saved: {_selectedEvent.Name}";
        }

        private void OnExecuteClick(object sender, RoutedEventArgs e)
        {
            try { File.AppendAllText(LogFile, $"OnExecuteClick: QueryBox empty={string.IsNullOrWhiteSpace(QueryBox.Text)}, _ssms null={_ssms == null}\n"); } catch { }
            if (string.IsNullOrWhiteSpace(QueryBox.Text) || _ssms == null) return;

            ExecuteEventQuery(QueryBox.Text, _selectedEvent?.Name ?? "Ad-hoc");
        }

        private void ExecuteEventQuery(string queryText, string eventName)
        {
            try
            {
                // Get connection info before opening new query
                var (server, database) = _ssms.GetActiveConnectionInfo();

                StatusBar.Text = $"Executing: {eventName}...";
                var sw = Stopwatch.StartNew();
                _ssms.OpenNewQueryWithText(queryText);
                _ssms.ExecuteQuery();
                sw.Stop();
                StatusBar.Text = $"Executed: {eventName} ({sw.ElapsedMilliseconds}ms)";

                // Log to history
                try
                {
                    _historyRepo.Insert(new History.Entities.HistoryEntry
                    {
                        QueryText = queryText,
                        ServerName = server,
                        DatabaseName = database,
                        DurationMs = sw.ElapsedMilliseconds,
                        Status = "Executed"
                    });
                }
                catch (Exception histEx)
                {
                    try { File.AppendAllText(LogFile, $"History insert error: {histEx}\n"); } catch { }
                }
            }
            catch (Exception ex)
            {
                StatusBar.Text = $"Error: {ex.Message}";
                try { File.AppendAllText(LogFile, $"ExecuteEventQuery error: {ex}\n"); } catch { }
            }
        }

        private void OnQueryKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            {
                OnExecuteClick(sender, e);
                e.Handled = true;
            }
            else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
            {
                OnSaveClick(sender, e);
                e.Handled = true;
            }
        }

        private void OnFilterChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }
    }
}
