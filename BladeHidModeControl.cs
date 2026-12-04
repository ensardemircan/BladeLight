using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

internal static class BladeHidModeControl
{
    private const string PathPrefix = @"\\?\hid#vid_1a2c&pid_9ef4&mi_01&col07#";
    private const ushort Vendor = 0x1A2C;
    private const ushort Product = 0x9EF4;
    private const ushort BladeRevision = 0x0116;
    private const int ReportBytes = 8;
    internal const int MaxBrightness = 13;

    internal static bool Detect()
    {
        return FindPaths().Count == 1;
    }

    internal static byte[] CreateLightingReport(int mode, int brightness, int speed, int profile)
    {
        if (mode < 0 || mode > 19 || brightness < 0 || brightness > MaxBrightness ||
            speed < 0 || speed > 2 || profile < 0 || profile > 2)
            throw new ArgumentOutOfRangeException("Işık ayarı desteklenen aralığın dışında.");
        return new byte[] { 7, 255, 255, (byte)mode, (byte)brightness,
            (byte)speed, (byte)(mode == 1 ? profile : 0), 0 };
    }

    internal static void Apply(int mode, int brightness, int speed, int profile = 2)
    {
        byte[] report = CreateLightingReport(mode, brightness, speed, profile);
        var paths = FindPaths();
        if (paths.Count == 0) throw new InvalidOperationException("Blade Plus ışık arayüzü bulunamadı. USB bağlantısını kontrol et.");
        if (paths.Count > 1) throw new InvalidOperationException("Aynı USB kimliğinde birden fazla klavye algılandı. Yalnızca Blade Plus'ı bağlı bırak.");
        using (var device = OpenVerified(paths[0]))
        {
            if (!HidD_SetFeature(device, report, report.Length))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private static List<string> FindPaths()
    {
        Guid hid;
        HidD_GetHidGuid(out hid);
        for (int attempt = 0; attempt < 2; attempt++)
        {
            uint size;
            int result = CM_Get_Device_Interface_List_SizeW(out size, ref hid, null, 0);
            if (result != 0 || size == 0 || size > 65536)
                throw new InvalidOperationException("USB arayüz listesi okunamadı (0x" + result.ToString("X") + ").");
            var paths = new char[size];
            result = CM_Get_Device_Interface_ListW(ref hid, null, paths, size, 0);
            if (result == 0x1A) continue; // A device arrived between the two calls.
            if (result != 0)
                throw new InvalidOperationException("USB arayüz listesi okunamadı (0x" + result.ToString("X") + ").");
            var matches = new List<string>();
            foreach (string path in new string(paths).Split('\0'))
            {
                if (path.StartsWith(PathPrefix, StringComparison.OrdinalIgnoreCase))
                    matches.Add(path);
            }
            return matches;
        }
        throw new InvalidOperationException("USB aygıt listesi değişti. Yeniden dene.");
    }

    private static SafeFileHandle OpenVerified(string path)
    {
        // SetFeature needs a handle to the vendor collection. No other collections are opened.
        var device = CreateFileW(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (device.IsInvalid)
        {
            int error = Marshal.GetLastWin32Error();
            device.Dispose();
            throw new Win32Exception(error);
        }
        try
        {
            var attributes = new HidAttributes { Size = Marshal.SizeOf(typeof(HidAttributes)) };
            if (!HidD_GetAttributes(device, ref attributes))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            if (attributes.Vendor != Vendor || attributes.Product != Product || attributes.Revision != BladeRevision)
                throw new InvalidOperationException("Klavye USB sürümü eşleşmedi. Bu araç Blade Plus 1.16 için hazır.");

            IntPtr preparsed;
            if (!HidD_GetPreparsedData(device, out preparsed))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                HidCaps capabilities;
                if (HidP_GetCaps(preparsed, out capabilities) != 0x00110000)
                    throw new InvalidOperationException("HID tanımı okunamadı.");
                if (capabilities.Page != 0xFF01 || capabilities.Usage != 1 ||
                    capabilities.Feature != ReportBytes || capabilities.Output != ReportBytes)
                    throw new InvalidOperationException("Klavye ışık kanalı beklenen tanımla eşleşmedi.");
            }
            finally { HidD_FreePreparsedData(preparsed); }
            return device;
        }
        catch
        {
            device.Dispose();
            throw;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HidAttributes
    {
        internal int Size;
        internal ushort Vendor, Product, Revision;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HidCaps
    {
        internal ushort Usage, Page, Input, Output, Feature;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] internal ushort[] Reserved;
        internal ushort LinkNodes, InputButtons, InputValues, InputIndices, OutputButtons, OutputValues,
            OutputIndices, FeatureButtons, FeatureValues, FeatureIndices;
    }

    [DllImport("hid.dll")]
    private static extern void HidD_GetHidGuid(out Guid hidGuid);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CM_Get_Device_Interface_List_SizeW(out uint length, ref Guid guid, string deviceId, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CM_Get_Device_Interface_ListW(ref Guid guid, string deviceId, [Out] char[] paths, uint size, uint flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security,
        uint disposition, uint flags, IntPtr template);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_GetAttributes(SafeFileHandle device, ref HidAttributes attributes);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr data);

    [DllImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_FreePreparsedData(IntPtr data);

    [DllImport("hid.dll")]
    private static extern int HidP_GetCaps(IntPtr data, out HidCaps capabilities);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_SetFeature(SafeFileHandle device, byte[] report, int size);
}
