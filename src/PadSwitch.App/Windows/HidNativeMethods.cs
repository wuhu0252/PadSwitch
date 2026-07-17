using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PadSwitch.App.Windows;

/// <summary>
/// Windows HID Parser API 的最小声明集。结构布局严格对应 hidpi.h；Surface Switch 属于
/// Digitizers Usage Page (0x0D) 的标准 Feature Usage (0x57)。
/// </summary>
internal static class HidNativeMethods
{
    internal const int HidpStatusSuccess = 0x00110000;
    internal const uint GenericRead = 0x80000000;
    internal const uint GenericWrite = 0x40000000;
    internal const uint FileShareRead = 0x00000001;
    internal const uint FileShareWrite = 0x00000002;
    internal const uint OpenExisting = 3;
    internal const ushort DigitizerUsagePage = 0x000D;
    internal const ushort TouchPadUsage = 0x0005;
    internal const ushort SurfaceSwitchUsage = 0x0057;

    internal enum HidpReportType
    {
        Input,
        Output,
        Feature
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HidpCaps
    {
        internal ushort Usage;
        internal ushort UsagePage;
        internal ushort InputReportByteLength;
        internal ushort OutputReportByteLength;
        internal ushort FeatureReportByteLength;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
        internal ushort[] Reserved;

        internal ushort NumberLinkCollectionNodes;
        internal ushort NumberInputButtonCaps;
        internal ushort NumberInputValueCaps;
        internal ushort NumberInputDataIndices;
        internal ushort NumberOutputButtonCaps;
        internal ushort NumberOutputValueCaps;
        internal ushort NumberOutputDataIndices;
        internal ushort NumberFeatureButtonCaps;
        internal ushort NumberFeatureValueCaps;
        internal ushort NumberFeatureDataIndices;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HidpValueCaps
    {
        internal ushort UsagePage;
        internal byte ReportId;
        internal byte IsAlias;
        internal ushort BitField;
        internal ushort LinkCollection;
        internal ushort LinkUsage;
        internal ushort LinkUsagePage;
        internal byte IsRange;
        internal byte IsStringRange;
        internal byte IsDesignatorRange;
        internal byte IsAbsolute;
        internal byte HasNull;
        internal byte Reserved;
        internal ushort BitSize;
        internal ushort ReportCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
        internal ushort[] Reserved2;

        internal uint UnitsExponent;
        internal uint Units;
        internal int LogicalMinimum;
        internal int LogicalMaximum;
        internal int PhysicalMinimum;
        internal int PhysicalMaximum;
        internal HidpCapsUnion Caps;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HidpButtonCaps
    {
        internal ushort UsagePage;
        internal byte ReportId;
        internal byte IsAlias;
        internal ushort BitField;
        internal ushort LinkCollection;
        internal ushort LinkUsage;
        internal ushort LinkUsagePage;
        internal byte IsRange;
        internal byte IsStringRange;
        internal byte IsDesignatorRange;
        internal byte IsAbsolute;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)]
        internal uint[] Reserved;

        internal HidpCapsUnion Caps;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct HidpCapsUnion
    {
        [FieldOffset(0)]
        internal HidpRange Range;

        [FieldOffset(0)]
        internal HidpNotRange NotRange;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HidpRange
    {
        internal ushort UsageMinimum;
        internal ushort UsageMaximum;
        internal ushort StringMinimum;
        internal ushort StringMaximum;
        internal ushort DesignatorMinimum;
        internal ushort DesignatorMaximum;
        internal ushort DataIndexMinimum;
        internal ushort DataIndexMaximum;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct HidpNotRange
    {
        internal ushort Usage;
        internal ushort Reserved1;
        internal ushort StringIndex;
        internal ushort Reserved2;
        internal ushort DesignatorIndex;
        internal ushort Reserved3;
        internal ushort DataIndex;
        internal ushort Reserved4;
    }

    [DllImport("hid.dll")]
    internal static extern void HidD_GetHidGuid(out Guid hidGuid);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool HidD_GetPreparsedData(
        SafeFileHandle device,
        out IntPtr preparsedData);

    [DllImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

    [DllImport("hid.dll")]
    internal static extern int HidP_GetCaps(
        IntPtr preparsedData,
        out HidpCaps capabilities);

    [DllImport("hid.dll")]
    internal static extern int HidP_GetValueCaps(
        HidpReportType reportType,
        [Out] HidpValueCaps[] valueCaps,
        ref ushort valueCapsLength,
        IntPtr preparsedData);

    [DllImport("hid.dll")]
    internal static extern int HidP_GetButtonCaps(
        HidpReportType reportType,
        [Out] HidpButtonCaps[] buttonCaps,
        ref ushort buttonCapsLength,
        IntPtr preparsedData);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool HidD_GetFeature(
        SafeFileHandle device,
        byte[] reportBuffer,
        int reportBufferLength);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool HidD_SetFeature(
        SafeFileHandle device,
        byte[] reportBuffer,
        int reportBufferLength);

    [DllImport("hid.dll")]
    internal static extern int HidP_GetUsageValue(
        HidpReportType reportType,
        ushort usagePage,
        ushort linkCollection,
        ushort usage,
        out uint usageValue,
        IntPtr preparsedData,
        byte[] report,
        uint reportLength);

    [DllImport("hid.dll")]
    internal static extern int HidP_SetUsageValue(
        HidpReportType reportType,
        ushort usagePage,
        ushort linkCollection,
        ushort usage,
        uint usageValue,
        IntPtr preparsedData,
        byte[] report,
        uint reportLength);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern SafeFileHandle CreateFile(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);
}

