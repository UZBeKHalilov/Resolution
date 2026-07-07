using System;
using System.Threading;
using System.Runtime.InteropServices;
using NvAPIWrapper;
using NvAPIWrapper.Display;

class DisplayManager
{
    // --- Win32 for Resolution & Gamma ---
    [DllImport("user32.dll")]
    public static extern int EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);
    [DllImport("user32.dll")]
    public static extern int ChangeDisplaySettings(ref DEVMODE devMode, int flags);
    [DllImport("gdi32.dll")]
    public static extern bool SetDeviceGammaRamp(IntPtr hDC, ref GammaRamp lpRamp);
    [DllImport("user32.dll")]
    public static extern IntPtr GetDC(IntPtr hWnd);

    public const int ENUM_CURRENT_SETTINGS = -1;
    public const int CDS_UPDATEREGISTRY = 0x01;

    [StructLayout(LayoutKind.Sequential)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion; public short dmDriverVersion; public short dmSize;
        public short dmDriverExtra; public int dmFields; public int dmPositionX;
        public int dmPositionY; public int dmDisplayOrientation; public int dmDisplayFixedOutput;
        public short dmColor; public short dmDuplex; public short dmYResolution;
        public short dmTTOption; public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels; public short dmBitsPerPel; public int dmPelsWidth;
        public int dmPelsHeight; public int dmDisplayFlags; public int dmDisplayFrequency;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GammaRamp
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public ushort[] Red;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public ushort[] Green;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)] public ushort[] Blue;
    }

    static void Main()
    {
        // Initialize NVIDIA API
        NVIDIA.Initialize();
        DEVMODE currentMode = new DEVMODE();
        currentMode.dmSize = (short)Marshal.SizeOf(currentMode);

        if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref currentMode) != 0)
        {
            switch (currentMode.dmPelsWidth)
            {
                case 1920:
                    Console.WriteLine("Current Resolution: 1920x1080");
                    break;
                case 1080:
                    Console.WriteLine("Current Resolution: 1080x1080");
                    break;
                default:
                    Console.WriteLine($"Current Resolution: {currentMode.dmPelsWidth}x{currentMode.dmPelsHeight}");
                    break;
            }
            if (currentMode.dmPelsWidth == 1920)
            {
                // Stretched gaming profile: Gamma 1.40, Brightness 55%, Contrast 67%, Vibrance 100%
                ApplySettings(1080, 1080, 165, 1.37, 55, 67, 100);
                Console.WriteLine("Switched to Stretched (1080x1080, G1.40 B55 C67 DV100)");
            }
            else
            {
                // Default profile: neutral color (Gamma 1.0, Brightness 50%, Contrast 50%, Vibrance 50%)
                ApplySettings(1920, 1080, 165, 1.0, 50, 50, 50);
                Console.WriteLine("Switched to Default (1920x1080, neutral)");
            }
        }

        NVIDIA.Unload();
    }

    static void ApplySettings(int width, int height, int refresh, double gamma, int brightness, int contrast, int vibrance)
    {
        // 1. Change Resolution & Refresh Rate
        DEVMODE dm = new DEVMODE { dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)) };
        if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm) != 0)
        {
            dm.dmPelsWidth = width;
            dm.dmPelsHeight = height;
            dm.dmDisplayFrequency = refresh;
            dm.dmFields = 0x40000 | 0x80000 | 0x400000;

            int result = ChangeDisplaySettings(ref dm, CDS_UPDATEREGISTRY);

            // CRITICAL: Wait for the driver to finish the resolution hand-shake.
            // Without this, the driver resets the Gamma LUT immediately after the switch.
            Thread.Sleep(200);
        }

        // 2. Set Digital Vibrance (NVAPI)
        // We do this before Gamma because NVAPI calls can also trigger LUT refreshes.
        try
        {
            var displays = Display.GetDisplays();
            foreach (var display in displays)
            {
                display.DigitalVibranceControl.CurrentLevel = vibrance;
            }
        }
        catch (Exception ex) { Console.WriteLine("NVAPI Error: " + ex.Message); }

        // 3. Set Gamma Ramp (gamma + brightness + contrast baked into the LUT)
        //    NVCP convention: brightness/contrast use 50 as the neutral midpoint.
        double b = (brightness - 50) / 50.0;  // -1.0 .. +1.0  (additive offset)
        double c = contrast / 50.0;           //  0.0 .. +2.0  (multiplier, 1.0 = neutral)

        GammaRamp ramp = new GammaRamp { Red = new ushort[256], Green = new ushort[256], Blue = new ushort[256] };
        for (int i = 0; i < 256; i++)
        {
            double v = i / 255.0;

            v = Math.Pow(v, 1.0 / gamma);   // gamma
            v = (v - 0.5) * c + 0.5;        // contrast (pivots around mid-grey)
            v += b;                         // brightness

            v = Math.Max(0.0, Math.Min(1.0, v));   // clamp to [0,1]

            ushort value = (ushort)(v * 65535.0);
            ramp.Red[i] = ramp.Green[i] = ramp.Blue[i] = value;
        }

        IntPtr screenDC = GetDC(IntPtr.Zero);
        bool success = SetDeviceGammaRamp(screenDC, ref ramp);

        if (!success) Console.WriteLine("Failed to set Gamma Ramp.");
    }
}
