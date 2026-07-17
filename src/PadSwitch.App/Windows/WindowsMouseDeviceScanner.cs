using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using PadSwitch.App.Services;
using PadSwitch.Core;

namespace PadSwitch.App.Windows;

/// <summary>
/// 通过 SetupAPI 枚举“当前存在”的鼠标接口，再沿 Configuration Manager 父设备链向上查找
/// USB 或蓝牙总线。该方法不会把历史上连接过、当前已移除的设备算进去。
/// </summary>
public sealed class WindowsMouseDeviceScanner
{
    private static readonly NativeMethods.DevPropKey BusReportedDescriptionKey = new()
    {
        FormatId = new Guid("540B947E-8B40-45BC-A8A2-6A0B894CBDA2"),
        PropertyId = 4
    };

    private static readonly NativeMethods.DevPropKey ContainerIdKey = new()
    {
        FormatId = new Guid("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"),
        PropertyId = 2
    };

    private readonly AppLogger _logger;

    public WindowsMouseDeviceScanner(AppLogger logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<MouseDevice> Scan()
    {
        var candidates = ScanCandidatesForDiagnostics();
        var classified = new List<MouseDevice>();
        foreach (var candidate in candidates)
        {
            var device = MouseDeviceClassifier.Classify(candidate);
            _logger.Info(device is null
                ? $"忽略鼠标候选: {candidate.FriendlyName}"
                : $"检测到外接鼠标: {device.Name} ({device.Bus})");

            if (device is not null)
            {
                classified.Add(device);
            }
        }

        // 同一只物理鼠标可能发布多个 HID 接口。ContainerId 或物理父节点可将它们合并，
        // 避免仪表盘显示虚假的鼠标数量。
        return classified
            .GroupBy(device => device.PhysicalGroupId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }

    /// <summary>
    /// 返回未分类的当前鼠标接口，仅供诊断和实机测试查看父设备链。正常自动化使用 Scan。
    /// </summary>
    public IReadOnlyList<MouseDeviceCandidate> ScanCandidatesForDiagnostics()
    {
        var mouseGuid = NativeMethods.GuidDeviceInterfaceMouse;
        var infoSet = NativeMethods.SetupDiGetClassDevs(
            ref mouseGuid,
            null,
            IntPtr.Zero,
            NativeMethods.DigcfPresent | NativeMethods.DigcfDeviceInterface);

        if (infoSet == new IntPtr(-1))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法枚举鼠标设备");
        }

        try
        {
            var candidates = new List<MouseDeviceCandidate>();
            for (uint index = 0; ; index++)
            {
                var interfaceData = new NativeMethods.SpDeviceInterfaceData
                {
                    Size = Marshal.SizeOf<NativeMethods.SpDeviceInterfaceData>()
                };

                if (!NativeMethods.SetupDiEnumDeviceInterfaces(
                        infoSet,
                        IntPtr.Zero,
                        ref mouseGuid,
                        index,
                        ref interfaceData))
                {
                    var error = Marshal.GetLastWin32Error();
                    if (error == NativeMethods.ErrorNoMoreItems)
                    {
                        break;
                    }

                    throw new Win32Exception(error, "枚举鼠标接口失败");
                }

                candidates.Add(ReadCandidate(infoSet, ref interfaceData));
            }

            return candidates;
        }
        finally
        {
            _ = NativeMethods.SetupDiDestroyDeviceInfoList(infoSet);
        }
    }

    private static MouseDeviceCandidate ReadCandidate(
        IntPtr infoSet,
        ref NativeMethods.SpDeviceInterfaceData interfaceData)
    {
        var infoData = new NativeMethods.SpDevInfoData
        {
            Size = Marshal.SizeOf<NativeMethods.SpDevInfoData>()
        };

        // 第一次调用只获取所需缓冲区大小。ERROR_INSUFFICIENT_BUFFER 是正常结果。
        _ = NativeMethods.SetupDiGetDeviceInterfaceDetail(
            infoSet,
            ref interfaceData,
            IntPtr.Zero,
            0,
            out var requiredSize,
            ref infoData);
        var detailError = Marshal.GetLastWin32Error();
        if (requiredSize == 0 || detailError != NativeMethods.ErrorInsufficientBuffer)
        {
            throw new Win32Exception(detailError, "读取鼠标接口大小失败");
        }

        var detailBuffer = Marshal.AllocHGlobal((int)requiredSize);
        try
        {
            // SP_DEVICE_INTERFACE_DETAIL_DATA 在 x64 下因对齐要求 cbSize=8，在 x86 下为 6。
            Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);
            if (!NativeMethods.SetupDiGetDeviceInterfaceDetail(
                    infoSet,
                    ref interfaceData,
                    detailBuffer,
                    requiredSize,
                    out _,
                    ref infoData))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "读取鼠标接口详情失败");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(detailBuffer);
        }

        var instanceId = GetInstanceId(infoSet, ref infoData);
        var ancestorNodes = GetAncestorNodes(infoData.DevInst);
        var ancestors = ancestorNodes.Select(node => node.InstanceId).ToList();
        var friendlyName = FirstNonEmpty(
            GetDevicePropertyString(infoSet, ref infoData, BusReportedDescriptionKey),
            GetAncestorBusDescription(ancestorNodes),
            GetRegistryPropertyString(infoSet, ref infoData, NativeMethods.SpdrpFriendlyName),
            GetRegistryPropertyString(infoSet, ref infoData, NativeMethods.SpdrpDeviceDesc),
            "HID mouse");
        var description = GetRegistryPropertyString(infoSet, ref infoData, NativeMethods.SpdrpDeviceDesc);
        var enumerator = GetRegistryPropertyString(infoSet, ref infoData, NativeMethods.SpdrpEnumeratorName);
        var capabilities = GetRegistryPropertyDword(infoSet, ref infoData, NativeMethods.SpdrpCapabilities);
        var containerId = GetContainerId(infoSet, ref infoData);
        var physicalGroup = FirstNonEmpty(
            containerId,
            ancestors.FirstOrDefault(id =>
                id.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase) ||
                id.StartsWith("BTH", StringComparison.OrdinalIgnoreCase)),
            instanceId);

        return new MouseDeviceCandidate(
            instanceId,
            friendlyName,
            description,
            enumerator,
            ancestors,
            physicalGroup,
            (capabilities & 0x00000004) != 0);
    }

    private static string GetInstanceId(IntPtr infoSet, ref NativeMethods.SpDevInfoData infoData)
    {
        var buffer = new StringBuilder(512);
        if (!NativeMethods.SetupDiGetDeviceInstanceId(infoSet, ref infoData, buffer, buffer.Capacity, out _))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "读取设备实例 ID 失败");
        }

        return buffer.ToString();
    }

    private static IReadOnlyList<DeviceNode> GetAncestorNodes(uint deviceInstance)
    {
        var result = new List<DeviceNode>();
        var current = deviceInstance;
        for (var depth = 0; depth < 12; depth++)
        {
            if (NativeMethods.CM_Get_Parent(out var parent, current, 0) != NativeMethods.CrSuccess)
            {
                break;
            }

            var buffer = new StringBuilder(512);
            if (NativeMethods.CM_Get_Device_ID(parent, buffer, buffer.Capacity, 0) != NativeMethods.CrSuccess)
            {
                break;
            }

            result.Add(new DeviceNode(parent, buffer.ToString()));
            current = parent;
        }

        return result;
    }

    private static string GetAncestorBusDescription(IEnumerable<DeviceNode> nodes)
    {
        foreach (var node in nodes)
        {
            var value = GetDevNodePropertyString(node.DeviceInstance, BusReportedDescriptionKey);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return string.Empty;
    }

    private static string GetDevNodePropertyString(uint deviceInstance, NativeMethods.DevPropKey key)
    {
        var buffer = new byte[2048];
        var size = (uint)buffer.Length;
        return NativeMethods.CM_Get_DevNode_Property(
            deviceInstance,
            ref key,
            out _,
            buffer,
            ref size,
            0) == NativeMethods.CrSuccess
            ? DecodeNullTerminatedUnicode(buffer)
            : string.Empty;
    }

    private static string GetRegistryPropertyString(
        IntPtr infoSet,
        ref NativeMethods.SpDevInfoData infoData,
        uint property)
    {
        var buffer = new byte[2048];
        return NativeMethods.SetupDiGetDeviceRegistryProperty(
            infoSet,
            ref infoData,
            property,
            out _,
            buffer,
            (uint)buffer.Length,
            out _)
            ? DecodeNullTerminatedUnicode(buffer)
            : string.Empty;
    }

    private static string GetDevicePropertyString(
        IntPtr infoSet,
        ref NativeMethods.SpDevInfoData infoData,
        NativeMethods.DevPropKey key)
    {
        var buffer = new byte[2048];
        return NativeMethods.SetupDiGetDeviceProperty(
            infoSet,
            ref infoData,
            ref key,
            out _,
            buffer,
            (uint)buffer.Length,
            out _,
            0)
            ? DecodeNullTerminatedUnicode(buffer)
            : string.Empty;
    }

    private static uint GetRegistryPropertyDword(
        IntPtr infoSet,
        ref NativeMethods.SpDevInfoData infoData,
        uint property)
    {
        var buffer = new byte[4];
        return NativeMethods.SetupDiGetDeviceRegistryProperty(
            infoSet,
            ref infoData,
            property,
            out _,
            buffer,
            (uint)buffer.Length,
            out var required) && required >= 4
            ? BitConverter.ToUInt32(buffer)
            : 0;
    }

    private static string GetContainerId(
        IntPtr infoSet,
        ref NativeMethods.SpDevInfoData infoData)
    {
        var key = ContainerIdKey;
        var buffer = new byte[16];
        if (!NativeMethods.SetupDiGetDeviceProperty(
                infoSet,
                ref infoData,
                ref key,
                out _,
                buffer,
                (uint)buffer.Length,
                out var required,
                0) || required < 16)
        {
            return string.Empty;
        }

        return new Guid(buffer).ToString("D");
    }

    private static string DecodeNullTerminatedUnicode(byte[] buffer)
    {
        var value = Encoding.Unicode.GetString(buffer);
        var terminator = value.IndexOf('\0');
        return terminator >= 0 ? value[..terminator] : value;
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.First(value => !string.IsNullOrWhiteSpace(value))!;

    private sealed record DeviceNode(uint DeviceInstance, string InstanceId);
}
