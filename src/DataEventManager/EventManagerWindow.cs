using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;
using DataEventManager.Events.UI;

namespace DataEventManager
{
    [Guid("d1e2f3a4-b5c6-7890-abcd-ef1234567890")]
    public class EventManagerWindow : ToolWindowPane
    {
        public EventManagerWindow() : base(null)
        {
            Caption = "Event Manager";
            Content = new EventManagerControl();
        }

        public EventManagerControl Control => Content as EventManagerControl;
    }
}
