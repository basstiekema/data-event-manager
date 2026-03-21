using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DataEventManager.Core.Ssms;
using DataEventManager.History.Entities;
using DataEventManager.History.Repositories;

namespace DataEventManager.History.UI
{
    public partial class HistoryControl : UserControl
    {
        private readonly HistoryRepository _repo = new HistoryRepository();
        private SsmsInterop _ssms;
        private HistoryEntry _selectedEntry;

        public HistoryControl()
        {
            InitializeComponent();
            LoadHistory();
        }

        public void SetSsmsInterop(SsmsInterop ssms)
        {
            _ssms = ssms;
        }

        public void LogExecution(string queryText, string serverName = null, string databaseName = null)
        {
            var entry = new HistoryEntry
            {
                QueryText = queryText,
                ServerName = serverName,
                DatabaseName = databaseName,
                Status = "Executed"
            };
            _repo.Insert(entry);
        }

        private void LoadHistory()
        {
            var search = SearchBox?.Text?.Trim() ?? "";
            List<HistoryEntry> entries;

            if (string.IsNullOrEmpty(search))
                entries = _repo.GetRecent();
            else
                entries = _repo.Search(search);

            HistoryGrid.ItemsSource = entries;
            StatusBar.Text = $"{entries.Count} entries";
        }

        private void OnHistorySelected(object sender, SelectionChangedEventArgs e)
        {
            _selectedEntry = HistoryGrid.SelectedItem as HistoryEntry;
            if (_selectedEntry != null)
            {
                QueryDetailBox.Text = _selectedEntry.QueryText;
            }
        }

        private void OnHistoryDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_selectedEntry == null || _ssms == null) return;

            _ssms.OpenNewQueryWithText(_selectedEntry.QueryText);
            StatusBar.Text = "Query opened in new tab";
        }

        private void OnSearchChanged(object sender, TextChangedEventArgs e)
        {
            LoadHistory();
        }

        private void OnRefreshClick(object sender, RoutedEventArgs e)
        {
            LoadHistory();
        }

        private void OnClearAllClick(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Clear all execution history?",
                "Confirm Clear",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _repo.ClearAll();
                QueryDetailBox.Text = "";
                _selectedEntry = null;
                LoadHistory();
                StatusBar.Text = "History cleared";
            }
        }

        private void OnCopyClick(object sender, RoutedEventArgs e)
        {
            if (_selectedEntry == null) return;
            Clipboard.SetText(_selectedEntry.QueryText);
            StatusBar.Text = "Query copied to clipboard";
        }

        private void OnOpenInQueryClick(object sender, RoutedEventArgs e)
        {
            if (_selectedEntry == null || _ssms == null) return;
            _ssms.OpenNewQueryWithText(_selectedEntry.QueryText);
            StatusBar.Text = "Query opened in new tab";
        }
    }
}
