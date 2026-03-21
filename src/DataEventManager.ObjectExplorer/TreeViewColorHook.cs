using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DataEventManager.ObjectExplorer
{
    internal class TreeViewColorHook : NativeWindow
    {
        private const int WM_REFLECT = 0x2000;
        private const int WM_NOTIFY = 0x004E;
        private const int NM_CUSTOMDRAW = -12;
        private const int CDDS_PREPAINT = 0x00000001;
        private const int CDDS_ITEMPREPAINT = 0x00010001;
        private const int CDRF_NOTIFYITEMDRAW = 0x00000020;
        private const int CDRF_NEWFONT = 0x00000002;
        private const int CDRF_DODEFAULT = 0x00000000;

        [StructLayout(LayoutKind.Sequential)]
        private struct NMHDR
        {
            public IntPtr hwndFrom;
            public IntPtr idFrom;
            public int code;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NMCUSTOMDRAW
        {
            public NMHDR hdr;
            public int dwDrawStage;
            public IntPtr hdc;
            public int left, top, right, bottom;
            public IntPtr dwItemSpec;
            public uint uItemState;
            public IntPtr lItemlParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NMTVCUSTOMDRAW
        {
            public NMCUSTOMDRAW nmcd;
            public int clrText;
            public int clrTextBk;
            public int iLevel;
        }

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        private readonly TreeView _tree;
        private Dictionary<string, Color> _colorMap = new Dictionary<string, Color>();
        private HashSet<string> _boldSet = new HashSet<string>();
        private List<ColorRule> _colorRules = new List<ColorRule>();
        private IntPtr _boldFont = IntPtr.Zero;

        public TreeViewColorHook(TreeView tree)
        {
            _tree = tree;
            AssignHandle(tree.Handle);
        }

        public void SetColorMap(Dictionary<string, Color> colorMap)
        {
            _colorMap = colorMap ?? new Dictionary<string, Color>();
        }

        public void SetBoldSet(HashSet<string> boldSet)
        {
            _boldSet = boldSet ?? new HashSet<string>();
        }

        public void SetColorRules(List<ColorRule> rules)
        {
            _colorRules = rules ?? new List<ColorRule>();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (WM_REFLECT + WM_NOTIFY))
            {
                var nmhdr = (NMHDR)Marshal.PtrToStructure(m.LParam, typeof(NMHDR));

                if (nmhdr.code == NM_CUSTOMDRAW)
                {
                    var customDraw = (NMTVCUSTOMDRAW)Marshal.PtrToStructure(m.LParam, typeof(NMTVCUSTOMDRAW));

                    if (customDraw.nmcd.dwDrawStage == CDDS_PREPAINT)
                    {
                        m.Result = (IntPtr)CDRF_NOTIFYITEMDRAW;
                        return;
                    }

                    if (customDraw.nmcd.dwDrawStage == CDDS_ITEMPREPAINT)
                    {
                        var node = TreeNode.FromHandle(_tree, customDraw.nmcd.dwItemSpec);
                        if (node != null)
                        {
                            var text = node.Text;
                            Color? matchedColor = null;
                            bool isBold = false;

                            // 1. Check exact folder name matches
                            if (_colorMap.TryGetValue(text, out var folderColor))
                            {
                                matchedColor = folderColor;
                            }
                            if (_boldSet.Contains(text))
                            {
                                isBold = true;
                            }

                            // 2. Check pattern rules (first match wins)
                            if (!matchedColor.HasValue || !isBold)
                            {
                                foreach (var rule in _colorRules)
                                {
                                    if (rule.Matches(text))
                                    {
                                        try
                                        {
                                            if (!matchedColor.HasValue)
                                            {
                                                matchedColor = ColorTranslator.FromHtml(rule.Color);
                                            }
                                            if (!isBold && rule.IsBold)
                                            {
                                                isBold = true;
                                            }
                                        }
                                        catch { }
                                        break;
                                    }
                                }
                            }

                            if (matchedColor.HasValue || isBold)
                            {
                                if (matchedColor.HasValue)
                                {
                                    customDraw.clrText = ColorTranslator.ToWin32(matchedColor.Value);
                                    Marshal.StructureToPtr(customDraw, m.LParam, false);
                                }

                                if (isBold)
                                {
                                    EnsureFonts();
                                    if (_boldFont != IntPtr.Zero)
                                    {
                                        SelectObject(customDraw.nmcd.hdc, _boldFont);
                                    }
                                }

                                m.Result = (IntPtr)CDRF_NEWFONT;
                                return;
                            }
                        }

                        m.Result = (IntPtr)CDRF_DODEFAULT;
                        return;
                    }
                }
            }

            base.WndProc(ref m);
        }

        private void EnsureFonts()
        {
            if (_boldFont != IntPtr.Zero) return;

            try
            {
                using (var bold = new Font(_tree.Font, FontStyle.Bold))
                {
                    _boldFont = bold.ToHfont();
                }
            }
            catch { }
        }

        public void Detach()
        {
            ReleaseHandle();
            if (_boldFont != IntPtr.Zero)
            {
                DeleteObject(_boldFont);
                _boldFont = IntPtr.Zero;
            }
        }
    }
}
