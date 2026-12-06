using System;
using System.Windows.Forms;

namespace Masareefy.Multithreading
{
    public static class UiDispatch
    {
        public static void Post(Control control, Action update)
        {
            if (control.IsDisposed || control.Disposing || !control.IsHandleCreated) return;
            try
            {
                if (control.InvokeRequired)
                    control.BeginInvoke(new Action(() => { if (!control.IsDisposed && !control.Disposing) update(); }));
                else update();
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) when (!control.IsHandleCreated || control.IsDisposed) { }
        }
    }
}
