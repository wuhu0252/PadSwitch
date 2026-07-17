using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace PadSwitch.App.Windows;

public sealed record TouchpadHidCapability(
    string InstanceId,
    ushort FeatureReportLength,
    IReadOnlyList<string> FeatureValueUsages,
    IReadOnlyList<string> FeatureButtonUsages,
    bool CanOpenReadWrite,
    bool HasSurfaceSwitch);

/// <summary>
/// 枚举 Windows Precision Touchpad HID Top-Level Collection，并解析标准 Feature usages。
/// 设备路径只在进程内用于打开句柄，不写入日志或导出文件。
/// </summary>
public sealed class PrecisionTouchpadHidDevice
{
    public IReadOnlyList<TouchpadHidCapability> InspectCapabilities()
    {
        return EnumerateDevices()
            .Select(device => new TouchpadHidCapability(
                device.InstanceId,
                device.Capabilities.FeatureReportByteLength,
                device.ValueCapabilities.Select(DescribeValueCapability).ToList(),
                device.ButtonCapabilities.Select(DescribeButtonCapability).ToList(),
                CanOpenReadWrite(device.Path),
                FindSurfaceValueCapability(device.ValueCapabilities) is not null ||
                FindSurfaceButtonCapability(device.ButtonCapabilities) is not null))
            .ToList();
    }

    private static IReadOnlyList<TouchpadDeviceDescriptor> EnumerateDevices()
    {
        HidNativeMethods.HidD_GetHidGuid(out var hidGuid);
        var infoSet = NativeMethods.SetupDiGetClassDevs(
            ref hidGuid,
            null,
            IntPtr.Zero,
            NativeMethods.DigcfPresent | NativeMethods.DigcfDeviceInterface);
        if (infoSet == new IntPtr(-1))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法枚举 HID 设备");
        }

        try
        {
            var result = new List<TouchpadDeviceDescriptor>();
            for (uint index = 0; ; index++)
            {
                var interfaceData = new NativeMethods.SpDeviceInterfaceData
                {
                    Size = Marshal.SizeOf<NativeMethods.SpDeviceInterfaceData>()
                };
                if (!NativeMethods.SetupDiEnumDeviceInterfaces(
                        infoSet,
                        IntPtr.Zero,
                        ref hidGuid,
                        index,
                        ref interfaceData))
                {
                    var error = Marshal.GetLastWin32Error();
                    if (error == NativeMethods.ErrorNoMoreItems)
                    {
                        break;
                    }

                    throw new Win32Exception(error, "枚举 HID 接口失败");
                }

                var (path, instanceId) = GetDevicePathAndInstanceId(infoSet, ref interfaceData);
                using var handle = Open(path, 0);
                if (handle.IsInvalid || !HidNativeMethods.HidD_GetPreparsedData(handle, out var preparsedData))
                {
                    continue;
                }

                try
                {
                    if (HidNativeMethods.HidP_GetCaps(preparsedData, out var capabilities) !=
                        HidNativeMethods.HidpStatusSuccess ||
                        capabilities.UsagePage != HidNativeMethods.DigitizerUsagePage ||
                        capabilities.Usage != HidNativeMethods.TouchPadUsage)
                    {
                        continue;
                    }

                    var valueCapabilities = ReadValueCapabilities(preparsedData, capabilities.NumberFeatureValueCaps);
                    var buttonCapabilities = ReadButtonCapabilities(preparsedData, capabilities.NumberFeatureButtonCaps);
                    result.Add(new TouchpadDeviceDescriptor(
                        path,
                        instanceId,
                        capabilities,
                        valueCapabilities,
                        buttonCapabilities));
                }
                finally
                {
                    _ = HidNativeMethods.HidD_FreePreparsedData(preparsedData);
                }
            }

            return result;
        }
        finally
        {
            _ = NativeMethods.SetupDiDestroyDeviceInfoList(infoSet);
        }
    }

    private static (string Path, string InstanceId) GetDevicePathAndInstanceId(
        IntPtr infoSet,
        ref NativeMethods.SpDeviceInterfaceData interfaceData)
    {
        var infoData = new NativeMethods.SpDevInfoData
        {
            Size = Marshal.SizeOf<NativeMethods.SpDevInfoData>()
        };
        _ = NativeMethods.SetupDiGetDeviceInterfaceDetail(
            infoSet,
            ref interfaceData,
            IntPtr.Zero,
            0,
            out var requiredSize,
            ref infoData);
        if (requiredSize == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "读取 HID 接口大小失败");
        }

        var detail = Marshal.AllocHGlobal((int)requiredSize);
        try
        {
            Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
            if (!NativeMethods.SetupDiGetDeviceInterfaceDetail(
                    infoSet,
                    ref interfaceData,
                    detail,
                    requiredSize,
                    out _,
                    ref infoData))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "读取 HID 接口路径失败");
            }

            var path = Marshal.PtrToStringUni(IntPtr.Add(detail, 4)) ?? string.Empty;
            var instance = new StringBuilder(512);
            if (!NativeMethods.SetupDiGetDeviceInstanceId(
                    infoSet,
                    ref infoData,
                    instance,
                    instance.Capacity,
                    out _))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "读取 HID 实例 ID 失败");
            }

            return (path, instance.ToString());
        }
        finally
        {
            Marshal.FreeHGlobal(detail);
        }
    }

    private static IReadOnlyList<HidNativeMethods.HidpValueCaps> ReadValueCapabilities(
        IntPtr preparsedData,
        ushort count)
    {
        if (count == 0)
        {
            return [];
        }

        var capabilities = new HidNativeMethods.HidpValueCaps[count];
        var length = count;
        var status = HidNativeMethods.HidP_GetValueCaps(
            HidNativeMethods.HidpReportType.Feature,
            capabilities,
            ref length,
            preparsedData);
        return status == HidNativeMethods.HidpStatusSuccess
            ? capabilities.Take(length).ToList()
            : [];
    }

    private static IReadOnlyList<HidNativeMethods.HidpButtonCaps> ReadButtonCapabilities(
        IntPtr preparsedData,
        ushort count)
    {
        if (count == 0)
        {
            return [];
        }

        var capabilities = new HidNativeMethods.HidpButtonCaps[count];
        var length = count;
        var status = HidNativeMethods.HidP_GetButtonCaps(
            HidNativeMethods.HidpReportType.Feature,
            capabilities,
            ref length,
            preparsedData);
        return status == HidNativeMethods.HidpStatusSuccess
            ? capabilities.Take(length).ToList()
            : [];
    }

    private static SafeFileHandle Open(string path, uint access) => HidNativeMethods.CreateFile(
        path,
        access,
        HidNativeMethods.FileShareRead | HidNativeMethods.FileShareWrite,
        IntPtr.Zero,
        HidNativeMethods.OpenExisting,
        0,
        IntPtr.Zero);

    private static bool CanOpenReadWrite(string path)
    {
        using var handle = Open(path, HidNativeMethods.GenericRead | HidNativeMethods.GenericWrite);
        return !handle.IsInvalid;
    }

    private static HidNativeMethods.HidpValueCaps? FindSurfaceValueCapability(
        IEnumerable<HidNativeMethods.HidpValueCaps> capabilities) => capabilities
        .Cast<HidNativeMethods.HidpValueCaps?>()
        .FirstOrDefault(capability => capability is not null && ContainsUsage(
            capability.Value.UsagePage,
            capability.Value.IsRange,
            capability.Value.Caps.Range.UsageMinimum,
            capability.Value.Caps.Range.UsageMaximum,
            capability.Value.Caps.NotRange.Usage,
            HidNativeMethods.SurfaceSwitchUsage));

    private static HidNativeMethods.HidpButtonCaps? FindSurfaceButtonCapability(
        IEnumerable<HidNativeMethods.HidpButtonCaps> capabilities) => capabilities
        .Cast<HidNativeMethods.HidpButtonCaps?>()
        .FirstOrDefault(capability => capability is not null && ContainsUsage(
            capability.Value.UsagePage,
            capability.Value.IsRange,
            capability.Value.Caps.Range.UsageMinimum,
            capability.Value.Caps.Range.UsageMaximum,
            capability.Value.Caps.NotRange.Usage,
            HidNativeMethods.SurfaceSwitchUsage));

    private static bool ContainsUsage(
        ushort usagePage,
        byte isRange,
        ushort usageMinimum,
        ushort usageMaximum,
        ushort usage,
        ushort expected) => usagePage == HidNativeMethods.DigitizerUsagePage &&
        (isRange != 0 ? expected >= usageMinimum && expected <= usageMaximum : usage == expected);

    private static string DescribeValueCapability(HidNativeMethods.HidpValueCaps capability) =>
        $"page=0x{capability.UsagePage:X2},usage={DescribeUsage(capability.IsRange, capability.Caps)}," +
        $"report={capability.ReportId},bits={capability.BitSize},count={capability.ReportCount}";

    private static string DescribeButtonCapability(HidNativeMethods.HidpButtonCaps capability) =>
        $"page=0x{capability.UsagePage:X2},usage={DescribeUsage(capability.IsRange, capability.Caps)}," +
        $"report={capability.ReportId},button";

    private static string DescribeUsage(byte isRange, HidNativeMethods.HidpCapsUnion caps) => isRange != 0
        ? $"0x{caps.Range.UsageMinimum:X2}-0x{caps.Range.UsageMaximum:X2}"
        : $"0x{caps.NotRange.Usage:X2}";

    private sealed record TouchpadDeviceDescriptor(
        string Path,
        string InstanceId,
        HidNativeMethods.HidpCaps Capabilities,
        IReadOnlyList<HidNativeMethods.HidpValueCaps> ValueCapabilities,
        IReadOnlyList<HidNativeMethods.HidpButtonCaps> ButtonCapabilities);
}
