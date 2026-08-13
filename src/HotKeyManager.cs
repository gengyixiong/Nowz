using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Nowz
{
    internal sealed class HotKeyManager : NativeWindow, IDisposable
    {
        private const int HotKeyId = 0x4E5A;
        private const int WmHotKey = 0x0312;
        private const uint ModNoRepeat = 0x4000;
        private HotKeyDefinition current;

        public event EventHandler Pressed;

        public HotKeyManager()
        {
            CreateParams parameters = new CreateParams();
            parameters.Caption = "Nowz.HotKeyWindow";
            CreateHandle(parameters);
        }

        public bool Register(HotKeyDefinition definition)
        {
            if (definition == null || !definition.IsValid) return false;

            uint modifiers = (uint)definition.Modifiers | ModNoRepeat;
            bool registered = RegisterHotKey(Handle, HotKeyId, modifiers, (uint)definition.Key);
            if (registered) current = definition;
            return registered;
        }

        public bool TryChange(HotKeyDefinition definition)
        {
            HotKeyDefinition previous = current;
            UnregisterCurrent();

            if (Register(definition)) return true;

            if (previous != null) Register(previous);
            return false;
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmHotKey && message.WParam.ToInt32() == HotKeyId)
            {
                EventHandler handler = Pressed;
                if (handler != null) handler(this, EventArgs.Empty);
            }
            base.WndProc(ref message);
        }

        private void UnregisterCurrent()
        {
            if (current == null) return;
            UnregisterHotKey(Handle, HotKeyId);
            current = null;
        }

        public void Dispose()
        {
            UnregisterCurrent();
            DestroyHandle();
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr windowHandle, int id);
    }
}
