using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ChaveForte
{
    // Não lê o conteúdo da área de transferência. Só apaga a nossa própria
    // cópia, verificando a janela e a sequência enquanto mantém o bloqueio.
    internal sealed class ClipboardGuard
    {
        const uint UnicodeText = 13;
        const uint Movable = 0x0002;
        readonly IntPtr owner;
        readonly uint privacyFormat;
        uint version;
        public bool Pending { get; private set; }

        public ClipboardGuard(IntPtr handle)
        {
            owner = handle;
            privacyFormat = RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint RegisterClipboardFormat(string name);
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr window);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern bool EmptyClipboard();
        [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint format, IntPtr memory);
        [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags, UIntPtr size);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr memory);

        static IntPtr Prepare(byte[] bytes)
        {
            IntPtr memory = GlobalAlloc(Movable, new UIntPtr((uint)bytes.Length));
            if (memory == IntPtr.Zero) return IntPtr.Zero;
            IntPtr pointer = GlobalLock(memory);
            if (pointer == IntPtr.Zero) { GlobalFree(memory); return IntPtr.Zero; }
            try { Marshal.Copy(bytes, 0, pointer, bytes.Length); }
            finally { GlobalUnlock(memory); }
            return memory;
        }

        static void Release(IntPtr memory, int size)
        {
            if (memory == IntPtr.Zero) return;
            IntPtr pointer = GlobalLock(memory);
            if (pointer != IntPtr.Zero)
            {
                try { for (int i = 0; i < size; i++) Marshal.WriteByte(pointer, i, 0); }
                finally { GlobalUnlock(memory); }
            }
            GlobalFree(memory);
        }

        public bool Copy(string text)
        {
            if (String.IsNullOrEmpty(text) || owner == IntPtr.Zero || privacyFormat == 0) return false;
            byte[] bytes = new byte[(text.Length + 1) * 2];
            IntPtr secret = IntPtr.Zero, marker = IntPtr.Zero;
            try
            {
                Encoding.Unicode.GetBytes(text, 0, text.Length, bytes, 0);
                secret = Prepare(bytes);
                marker = Prepare(new byte[] { 1, 0, 0, 0 });
                if (secret == IntPtr.Zero || marker == IntPtr.Zero || !OpenClipboard(owner)) return false;
                try
                {
                    if (!EmptyClipboard()) return false;
                    Pending = false;
                    // Se a marca de privacidade falhar, a senha não será colocada.
                    if (SetClipboardData(privacyFormat, marker) == IntPtr.Zero) return false;
                    marker = IntPtr.Zero;
                    if (SetClipboardData(UnicodeText, secret) == IntPtr.Zero)
                    {
                        EmptyClipboard();
                        return false;
                    }
                    secret = IntPtr.Zero; // A memória agora pertence ao Windows.
                    Pending = true;
                }
                finally { CloseClipboard(); }
                version = GetClipboardSequenceNumber();
                return true;
            }
            finally
            {
                Array.Clear(bytes, 0, bytes.Length);
                Release(secret, bytes.Length);
                Release(marker, 4);
            }
        }

        public bool Replaced()
        {
            if (!Pending) return true;
            if (GetClipboardSequenceNumber() == version && GetClipboardOwner() == owner) return false;
            Pending = false;
            return true;
        }

        // 0 = já substituída, 1 = removida, -1 = temporariamente ocupada.
        public int ClearIfOwned()
        {
            if (!Pending) return 0;
            if (!OpenClipboard(owner)) return -1;
            try
            {
                if (Replaced() || !IsClipboardFormatAvailable(privacyFormat))
                {
                    Pending = false;
                    return 0;
                }
                if (!EmptyClipboard()) return -1;
                Pending = false;
                return 1;
            }
            finally { CloseClipboard(); }
        }
    }
}
