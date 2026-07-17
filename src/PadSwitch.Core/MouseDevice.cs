namespace PadSwitch.Core;

/// <summary>经过分类和去重后，可以触发自动切换的物理鼠标。</summary>
public sealed record MouseDevice(
    string Id,
    string Name,
    string Bus,
    string PhysicalGroupId,
    string DeviceKey);

/// <summary>
/// Windows 枚举器返回的原始候选设备。分类器会综合设备自身和父设备链判断它是
/// USB/蓝牙物理鼠标、内置设备，还是远程桌面/虚拟机生成的虚拟鼠标。
/// </summary>
public sealed record MouseDeviceCandidate(
    string InstanceId,
    string FriendlyName,
    string DeviceDescription,
    string EnumeratorName,
    IReadOnlyList<string> AncestorInstanceIds,
    string PhysicalGroupId,
    bool IsRemovable);

public static class MouseDeviceClassifier
{
    private static readonly string[] VirtualTokens =
    [
        "RDP", "REMOTE", "VIRTUAL", "VMBUS", "HYPER-V", "VMWARE",
        "VBOX", "PARSEC", "CITRIX", "SYNTHETIC"
    ];

    private static readonly string[] NonMouseTokens =
    [
        "TOUCHPAD", "TRACKPAD", "PRECISION TOUCHPAD", "DIGITIZER",
        "PEN", "TABLET", "DRAWING", "PRESENTATION", "CLICKER"
    ];

    /// <summary>返回 null 表示候选设备不应触发触控板禁用。</summary>
    public static MouseDevice? Classify(MouseDeviceCandidate candidate)
    {
        var searchable = string.Join('|',
            new[]
            {
                candidate.InstanceId,
                candidate.FriendlyName,
                candidate.DeviceDescription,
                candidate.EnumeratorName
            }.Concat(candidate.AncestorInstanceIds)).ToUpperInvariant();

        if (ContainsAny(searchable, VirtualTokens) || ContainsAny(searchable, NonMouseTokens))
        {
            return null;
        }

        if (LooksLikeKeyboardAuxiliaryMouseCollection(candidate))
        {
            return null;
        }

        // 只有设备父链明确落在 USB 或蓝牙总线上，才认定为外接物理设备。
        // I2C、ACPI、PS/2 等内置接口因此会自然被排除。
        var bus = ResolveBus(searchable);
        if (bus is null)
        {
            return null;
        }

        var name = FirstNonEmpty(candidate.FriendlyName, candidate.DeviceDescription, "External mouse");
        var groupId = FirstNonEmpty(candidate.PhysicalGroupId, candidate.InstanceId);
        return new MouseDevice(candidate.InstanceId, name, bus, groupId, BuildStableDeviceKey(candidate, bus));
    }

    private static string? ResolveBus(string searchable)
    {
        if (searchable.Contains("BTHLE", StringComparison.Ordinal) ||
            searchable.Contains("BLUETOOTH", StringComparison.Ordinal) ||
            searchable.Contains("BTHENUM", StringComparison.Ordinal))
        {
            return "Bluetooth";
        }

        return searchable.Contains("USB", StringComparison.Ordinal) ? "USB" : null;
    }

    private static bool ContainsAny(string source, IEnumerable<string> tokens) =>
        tokens.Any(token => source.Contains(token, StringComparison.Ordinal));

    /// <summary>
    /// 生成可跨重插和 USB 端口变化保存的本机纠错键。VID/PID 标识硬件型号，MI_xx 区分
    /// 同一复合设备中的键盘、鼠标等接口，避免忽略键盘辅助集合时连真正的鼠标接口一起
    /// 排除。没有标准硬件 ID 的设备才回退到物理分组 ID。
    /// </summary>
    private static string BuildStableDeviceKey(MouseDeviceCandidate candidate, string bus)
    {
        var ids = string.Join('|', new[] { candidate.InstanceId }.Concat(candidate.AncestorInstanceIds));
        var match = System.Text.RegularExpressions.Regex.Match(
            ids,
            @"VID_[0-9A-F]{4}&PID_[0-9A-F]{4}(?:&MI_[0-9A-F]{2})?",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase |
            System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        var hardwareId = match.Success
            ? match.Value.ToUpperInvariant()
            : FirstNonEmpty(candidate.PhysicalGroupId, candidate.InstanceId).ToUpperInvariant();
        return $"{bus.ToUpperInvariant()}:{hardwareId}";
    }

    /// <summary>
    /// 一些无线键盘接收器为了快捷键或固件功能，会额外发布一个鼠标 Top-Level Collection。
    /// Windows 因此把它列入鼠标接口，即使接收器根本没有配套鼠标。真实设备上这类接口通常
    /// 使用较高编号的 &amp;COLxx（例如 COL05/COL07），而主鼠标集合通常没有 COL 后缀或
    /// 使用 COL01。部分接收器会直接暴露真实产品名（例如 Gaming Keyboard），因此明确
    /// 写着 Keyboard/键盘且没有 Mouse/鼠标字样的设备也必须被排除。
    /// </summary>
    private static bool LooksLikeKeyboardAuxiliaryMouseCollection(MouseDeviceCandidate candidate)
    {
        // FriendlyName/总线描述通常是具体产品名；DeviceDescription 对所有鼠标接口常常
        // 都只是“HID-compliant mouse”。真实键盘因此可能表现为
        // “Gaming Keyboard | HID-compliant mouse”，不能让后者覆盖前者。
        var productName = candidate.FriendlyName.ToUpperInvariant();
        var explicitlyKeyboard = productName.Contains("KEYBOARD", StringComparison.Ordinal) ||
                                 productName.Contains("键盘", StringComparison.Ordinal);
        var genericReceiver = productName.Contains("RECEIVER", StringComparison.Ordinal) ||
                              productName.Contains("接收器", StringComparison.Ordinal);
        var explicitlyMouse = productName.Contains("MOUSE", StringComparison.Ordinal) ||
                              productName.Contains("TRACKBALL", StringComparison.Ordinal) ||
                              productName.Contains("鼠标", StringComparison.Ordinal) ||
                              productName.Contains("轨迹球", StringComparison.Ordinal);
        if (explicitlyKeyboard && !explicitlyMouse)
        {
            return true;
        }

        if (!genericReceiver || explicitlyMouse)
        {
            return false;
        }

        var instanceId = candidate.InstanceId.ToUpperInvariant();
        var collectionMarker = instanceId.IndexOf("&COL", StringComparison.Ordinal);
        if (collectionMarker < 0 || collectionMarker + 6 > instanceId.Length)
        {
            return false;
        }

        var collectionText = instanceId.Substring(collectionMarker + 4, 2);
        return int.TryParse(
                   collectionText,
                   System.Globalization.NumberStyles.HexNumber,
                   System.Globalization.CultureInfo.InvariantCulture,
                   out var collectionNumber) && collectionNumber > 1;
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.First(value => !string.IsNullOrWhiteSpace(value))!;
}
