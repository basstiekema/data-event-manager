using System;
using System.Text.RegularExpressions;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;

namespace DataEventManager.Core.Ssms
{
    public class SsmsInterop
    {
        private readonly DTE2 _dte;

        public SsmsInterop(DTE2 dte)
        {
            _dte = dte ?? throw new ArgumentNullException(nameof(dte));
        }

        /// <summary>
        /// Gets the active SSMS connection info (server, database) from the window caption.
        /// SSMS caption format: "SQLQuery1.sql - SERVERNAME.database (user (spid))"
        /// </summary>
        public (string Server, string Database) GetActiveConnectionInfo()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            try
            {
                var doc = _dte.ActiveDocument;
                if (doc == null) return (null, null);

                var caption = doc.ActiveWindow?.Caption ?? "";

                // SSMS query window caption: "SQLQuery1.sql - SERVER.database (user (52))"
                var match = Regex.Match(caption, @"-\s+(.+?)\.(.+?)\s+\(");
                if (match.Success)
                {
                    return (match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim());
                }

                // Fallback: try main window title
                var mainCaption = _dte.MainWindow?.Caption ?? "";
                match = Regex.Match(mainCaption, @"-\s+(.+?)\.(.+?)\s+[-\(]");
                if (match.Success)
                {
                    return (match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim());
                }
            }
            catch { }

            return (null, null);
        }

        public string GetActiveDocumentText()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            var doc = _dte.ActiveDocument;
            if (doc == null) return null;

            var textDoc = doc.Object("TextDocument") as TextDocument;
            if (textDoc == null) return null;

            var editPoint = textDoc.StartPoint.CreateEditPoint();
            return editPoint.GetText(textDoc.EndPoint);
        }

        public void SetActiveDocumentText(string text)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            var doc = _dte.ActiveDocument;
            if (doc == null) return;

            var textDoc = doc.Object("TextDocument") as TextDocument;
            if (textDoc == null) return;

            var editPoint = textDoc.StartPoint.CreateEditPoint();
            editPoint.ReplaceText(textDoc.EndPoint, text, 0);
        }

        public void OpenNewQueryWithText(string queryText)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            _dte.ExecuteCommand("File.NewQuery");

            // Set text after a short delay to let the window open
            System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
                new Action(() =>
                {
                    ThreadHelper.ThrowIfNotOnUIThread();
                    SetActiveDocumentText(queryText);
                }),
                System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }

        public void ExecuteQuery()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            try
            {
                _dte.ExecuteCommand("Query.Execute");
            }
            catch (Exception)
            {
                // Command may not be available if no query window is active
            }
        }

        public void ExecuteQueryText(string queryText)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            SetActiveDocumentText(queryText);
            ExecuteQuery();
        }
    }
}
