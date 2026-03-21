using System;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace DataEventManager.ObjectExplorer.UI
{
    [Guid("f3a4b5c6-d7e8-9012-abcd-ef3456789012")]
    public class OeSettingsWindow : ToolWindowPane
    {
        public OeSettingsControl Control { get; }

        public OeSettingsWindow() : base(null)
        {
            Caption = "Object Explorer Settings";
            Control = new OeSettingsControl();
            Content = Control;
        }

        public void SetReloadCallback(Action onSettingsChanged)
        {
            Control.SetReloadCallback(onSettingsChanged);
        }
    }
}
