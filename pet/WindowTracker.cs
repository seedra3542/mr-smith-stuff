using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace MrSmithPet
{
    /// <summary>Finds the foreground window so Mr Smith can perch on its top edge.</summary>
    public static class WindowTracker
    {
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);

        public static bool TryGetForeground(IntPtr own, out Rect dips)
        {
            dips = Rect.Empty;
            var h = GetForegroundWindow();
            if (h == IntPtr.Zero || h == own || IsIconic(h) || !IsWindowVisible(h)) return false;
            var cls = new StringBuilder(64); GetClassName(h, cls, 64);
            string c = cls.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd") return false;
            RECT r; if (!GetWindowRect(h, out r)) return false;
            var src = PresentationSource.FromVisual(Application.Current.MainWindow);
            if (src == null) return false;
            var m = src.CompositionTarget.TransformFromDevice;
            var a = m.Transform(new Point(r.L, r.T)); var b = m.Transform(new Point(r.R, r.B));
            dips = new Rect(a, b);
            return true;
        }
    }
}
