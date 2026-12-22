using System.Runtime.InteropServices;
using System.Windows.Input;

namespace ES.Business.Helpers
{
    public static class VirtualKeySimulator
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

        const int KEYEVENTF_KEYDOWN = 0x0000;
        const int KEYEVENTF_KEYUP = 0x0002;
        
        public static void SimulateKeyPress(Key key)
        {
            byte vkCode = MapKeyToVirtualKey(key);
            keybd_event(vkCode, 0, KEYEVENTF_KEYDOWN, 0);  // Key Down
            keybd_event(vkCode, 0, KEYEVENTF_KEYUP, 0);    // Key Up
        }

        // Map WPF Key enum to Virtual-Key Code
        private static byte MapKeyToVirtualKey(Key key)
        {
            switch (key)
            {
                case Key.A: return 0x41;  // Virtual key for 'A'
                case Key.B: return 0x42;  // Virtual key for 'B'
                case Key.C: return 0x43;  // Virtual key for 'C'
                case Key.D: return 0x44;  // Virtual key for 'D'
                case Key.E: return 0x45;  // Virtual key for 'E'
                case Key.F: return 0x46;  // Virtual key for 'F'
                case Key.G: return 0x47;  // Virtual key for 'G'
                case Key.H: return 0x48;  // Virtual key for 'H'
                case Key.I: return 0x49;  // Virtual key for 'I'
                case Key.J: return 0x4A;  // Virtual key for 'J'
                case Key.K: return 0x4B;  // Virtual key for 'K'
                case Key.L: return 0x4C;  // Virtual key for 'L'
                case Key.M: return 0x4D;  // Virtual key for 'M'
                case Key.N: return 0x4E;  // Virtual key for 'N'
                case Key.O: return 0x4F;  // Virtual key for 'O'
                case Key.P: return 0x50;  // Virtual key for 'P'
                case Key.Q: return 0x51;  // Virtual key for 'Q'
                case Key.R: return 0x52;  // Virtual key for 'R'
                case Key.S: return 0x53;  // Virtual key for 'S'
                case Key.T: return 0x54;  // Virtual key for 'T'
                case Key.U: return 0x55;  // Virtual key for 'U'
                case Key.V: return 0x56;  // Virtual key for 'V'
                case Key.W: return 0x57;  // Virtual key for 'W'
                case Key.X: return 0x58;  // Virtual key for 'X'
                case Key.Y: return 0x59;  // Virtual key for 'Y'
                case Key.Z: return 0x5A;  // Virtual key for 'Z'

                case Key.D0: return 0x30;  // Virtual key for '0'
                case Key.D1: return 0x31;  // Virtual key for '1'
                case Key.D2: return 0x32;  // Virtual key for '2'
                case Key.D3: return 0x33;  // Virtual key for '3'
                case Key.D4: return 0x34;  // Virtual key for '4'
                case Key.D5: return 0x35;  // Virtual key for '5'
                case Key.D6: return 0x36;  // Virtual key for '6'
                case Key.D7: return 0x37;  // Virtual key for '7'
                case Key.D8: return 0x38;  // Virtual key for '8'
                case Key.D9: return 0x39;  // Virtual key for '9'

                case Key.Enter: return 0x0D;  // Virtual key for 'Enter'
                case Key.Space: return 0x20;  // Virtual key for 'Space'
                case Key.Tab: return 0x09;    // Virtual key for 'Tab'
                case Key.Back: return 0x08;   // Virtual key for 'Backspace'

                case Key.Decimal: return 0x6E;  // Virtual key for '.'

                case Key.F1: return 0x70;  // Virtual key for 'F1'
                case Key.F2: return 0x71;  // Virtual key for 'F2'
                case Key.F3: return 0x72;  // Virtual key for 'F3'
                case Key.F4: return 0x73;  // Virtual key for 'F4'
                case Key.F5: return 0x74;  // Virtual key for 'F5'
                case Key.F6: return 0x75;  // Virtual key for 'F6'
                case Key.F7: return 0x76;  // Virtual key for 'F7'
                case Key.F8: return 0x77;  // Virtual key for 'F8'
                case Key.F9: return 0x78;  // Virtual key for 'F9'
                case Key.F10: return 0x79; // Virtual key for 'F10'
                case Key.F11: return 0x7A; // Virtual key for 'F11'
                case Key.F12: return 0x7B; // Virtual key for 'F12'

                case Key.Up: return 0x26;   // Virtual key for 'Up Arrow'
                case Key.Down: return 0x28; // Virtual key for 'Down Arrow'
                case Key.Left: return 0x25; // Virtual key for 'Left Arrow'
                case Key.Right: return 0x27; // Virtual key for 'Right Arrow'

                case Key.CapsLock: return 0x14;  // Virtual key for 'Caps Lock'
                case Key.NumLock: return 0x90;   // Virtual key for 'Num Lock'

                // Add any other keys here...

                default: return 0x00;  // Return 0x00 if no match found
            }
        }
    }
}
