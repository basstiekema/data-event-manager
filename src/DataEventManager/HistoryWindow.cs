using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;
using DataEventManager.History.UI;

namespace DataEventManager
{
    [Guid("e2f3a4b5-c6d7-8901-abcd-ef2345678901")]
    public class HistoryWindow : ToolWindowPane
    {
        public HistoryWindow() : base(null)
        {
            Caption = "Execution History";
            Content = new HistoryControl();
        }

        public HistoryControl Control => Content as HistoryControl;
    }
}
