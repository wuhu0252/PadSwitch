using PadSwitch.App.Services;
using PadSwitch.App.Windows;
using PadSwitch.Core;

var tests = new (string Name, Action Run)[]
{
    ("有鼠标时禁用触控板", () => Equal(TouchpadAction.Disable,
        AutomationPolicy.Decide(AutomationTrigger.MouseDevicesChanged, false, 1))),
    ("最后一只鼠标移除后启用触控板", () => Equal(TouchpadAction.Enable,
        AutomationPolicy.Decide(AutomationTrigger.MouseDevicesChanged, false, 0))),
    ("暂停期间忽略设备变化", () => Equal(TouchpadAction.None,
        AutomationPolicy.Decide(AutomationTrigger.MouseDevicesChanged, true, 1))),
    ("点击暂停立即启用触控板", () => Equal(TouchpadAction.Enable,
        AutomationPolicy.Decide(AutomationTrigger.PauseAutomation, false, 1))),
    ("应用退出前启用触控板", () => Equal(TouchpadAction.Enable,
        AutomationPolicy.Decide(AutomationTrigger.ApplicationExit, false, 1))),
    ("USB 鼠标通过分类", ClassifiesUsbMouse),
    ("蓝牙鼠标通过分类", ClassifiesBluetoothMouse),
    ("I2C 内置设备被忽略", IgnoresInternalI2cDevice),
    ("远程桌面虚拟鼠标被忽略", IgnoresRemoteMouse),
    ("外接触控板被忽略", IgnoresExternalTouchpad),
    ("无线键盘接收器的辅助鼠标集合被忽略", IgnoresKeyboardReceiverMouseCollection),
    ("明确标识为键盘的辅助鼠标集合被忽略", IgnoresNamedKeyboardMouseCollection),
    ("用户忽略键可跨 USB 端口保持稳定", UserIgnoreKeyIsStableAcrossUsbPorts),
    ("无线鼠标接收器的主鼠标集合被保留", ClassifiesWirelessMouseReceiver),
    ("设置可以完整保存和读取", SettingsRoundTrip),
    ("日志清理只选择 PadSwitch 日志", LogPolicyUsesWhitelist),
    ("日志会脱敏用户和应用路径", LogsArePrivacyFiltered),
    ("本机精确式触控板接口可读取", ReadsLocalPrecisionTouchpad),
    ("本机精确式触控板 HID 能力可读取", ReadsLocalPrecisionTouchpadHidCapabilities),
    ("本机鼠标设备可以通过 SetupAPI 枚举", EnumeratesLocalMouseDevices)
};

var failures = new List<string>();
foreach (var test in tests)
{
    try
    {
        test.Run();
        Console.WriteLine($"PASS  {test.Name}");
    }
    catch (Exception exception)
    {
        failures.Add($"{test.Name}: {exception.Message}");
        Console.WriteLine($"FAIL  {test.Name}\n      {exception.Message}");
    }
}

Console.WriteLine();
Console.WriteLine($"结果: {tests.Length - failures.Count}/{tests.Length} 通过");
if (failures.Count > 0)
{
    Environment.ExitCode = 1;
}

return;

static void ClassifiesUsbMouse()
{
    var candidate = Candidate(
        "HID\\VID_093A&PID_2510\\ABC",
        "USB Optical Mouse",
        ["USB\\VID_093A&PID_2510\\ABC"]);
    var result = MouseDeviceClassifier.Classify(candidate);
    NotNull(result);
    Equal("USB", result!.Bus);
}

static void ClassifiesBluetoothMouse()
{
    var candidate = Candidate(
        "HID\\VID_046D&PID_B023\\ABC",
        "Bluetooth Mouse",
        ["BTHLEDEVICE\\{00001812-0000-1000-8000-00805F9B34FB}_DEV_AABBCC"]);
    var result = MouseDeviceClassifier.Classify(candidate);
    NotNull(result);
    Equal("Bluetooth", result!.Bus);
}

static void IgnoresInternalI2cDevice()
{
    var candidate = Candidate(
        "HID\\VEN_ELAN&DEV_1234\\1",
        "HID-compliant mouse",
        ["ACPI\\ELAN1234\\1", "I2C\\ELAN1234\\1"]);
    Equal<MouseDevice?>(null, MouseDeviceClassifier.Classify(candidate));
}

static void IgnoresRemoteMouse()
{
    var candidate = Candidate(
        "ROOT\\RDP_MOU\\0000",
        "Remote Desktop Mouse",
        ["ROOT\\RDPDR\\0000"]);
    Equal<MouseDevice?>(null, MouseDeviceClassifier.Classify(candidate));
}

static void IgnoresExternalTouchpad()
{
    var candidate = Candidate(
        "HID\\VID_1234&PID_5678\\1",
        "USB Precision Touchpad",
        ["USB\\VID_1234&PID_5678\\1"]);
    Equal<MouseDevice?>(null, MouseDeviceClassifier.Classify(candidate));
}

static void IgnoresKeyboardReceiverMouseCollection()
{
    var candidate = Candidate(
        "HID\\VID_3554&PID_FA09&MI_01&COL05\\1",
        "2.4G Wireless Receiver",
        ["USB\\VID_3554&PID_FA09\\1"]);
    Equal<MouseDevice?>(null, MouseDeviceClassifier.Classify(candidate));
}

static void IgnoresNamedKeyboardMouseCollection()
{
    // 本机 2.4G 键盘重新枚举后会以这个名称和 COL07 出现在鼠标设备接口中。
    // 它只是键盘固件发布的辅助集合，不能让 PadSwitch 误以为仍连接着鼠标。
    var candidate = new MouseDeviceCandidate(
        "HID\\VID_258A&PID_010C&MI_01&COL07\\1",
        "Gaming Keyboard",
        "HID-compliant mouse",
        "HID",
        ["USB\\VID_258A&PID_010C\\1"],
        "USB\\VID_258A&PID_010C\\1",
        true);
    Equal<MouseDevice?>(null, MouseDeviceClassifier.Classify(candidate));
}

static void UserIgnoreKeyIsStableAcrossUsbPorts()
{
    var first = Candidate(
        "HID\\VID_1234&PID_5678&MI_00&COL01\\PORT_A",
        "USB Mouse",
        ["USB\\VID_1234&PID_5678&MI_00\\PORT_A"]);
    var second = Candidate(
        "HID\\VID_1234&PID_5678&MI_00&COL01\\PORT_B",
        "USB Mouse",
        ["USB\\VID_1234&PID_5678&MI_00\\PORT_B"]);
    var firstMouse = MouseDeviceClassifier.Classify(first);
    var secondMouse = MouseDeviceClassifier.Classify(second);
    NotNull(firstMouse);
    NotNull(secondMouse);
    Equal(firstMouse!.DeviceKey, secondMouse!.DeviceKey);
}

static void ClassifiesWirelessMouseReceiver()
{
    var candidate = Candidate(
        "HID\\VID_1234&PID_5678&MI_00&COL01\\1",
        "2.4G Wireless Receiver",
        ["USB\\VID_1234&PID_5678\\1"]);
    NotNull(MouseDeviceClassifier.Classify(candidate));
}

static void SettingsRoundTrip()
{
    var directory = Path.Combine(Path.GetTempPath(), $"PadSwitch.Tests-{Guid.NewGuid():N}");
    try
    {
        var store = new SettingsStore(directory);
        var expected = new AppSettings
        {
            Language = AppLanguage.English,
            Theme = AppTheme.Dark,
            CloseBehavior = CloseBehavior.HideToTray,
            NotificationsEnabled = false,
            StartWithWindows = false,
            FirstRunCompleted = true
        };
        expected.IgnoredMouseDevices.Add(new IgnoredMouseDevice("USB:VID_258A&PID_010C&MI_01", "Gaming Keyboard"));

        store.Save(expected);
        var actual = store.Load();
        Equal(expected.Language, actual.Language);
        Equal(expected.Theme, actual.Theme);
        Equal(expected.CloseBehavior, actual.CloseBehavior);
        Equal(expected.NotificationsEnabled, actual.NotificationsEnabled);
        Equal(expected.StartWithWindows, actual.StartWithWindows);
        Equal(expected.FirstRunCompleted, actual.FirstRunCompleted);
        Equal(expected.IgnoredMouseDevices.Single(), actual.IgnoredMouseDevices.Single());
    }
    finally
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }
}

static void LogPolicyUsesWhitelist()
{
    var root = Path.Combine(Path.GetTempPath(), $"PadSwitch.LogTests-{Guid.NewGuid():N}");
    Directory.CreateDirectory(root);
    try
    {
        var oldLog = CreateFile(root, "padswitch-20250101.log", 20, DateTime.UtcNow.AddDays(-31));
        _ = CreateFile(root, "family-photo.log", 100, DateTime.UtcNow.AddYears(-1));
        var selected = LogFilePolicy.SelectFilesToDelete(
            new DirectoryInfo(root).GetFiles(),
            DateTime.UtcNow,
            LogFilePolicy.DefaultRetention,
            LogFilePolicy.DefaultMaximumTotalBytes);

        Equal(1, selected.Count);
        Equal(oldLog.FullName, selected[0]);
    }
    finally
    {
        Directory.Delete(root, true);
    }
}

static void LogsArePrivacyFiltered()
{
    WithWindowsServices((logger, directory) =>
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        logger.Info($"user={Environment.UserName}; profile={profile}; data={directory}; app={AppContext.BaseDirectory}");
        var log = Directory.GetFiles(logger.LogDirectory, "padswitch-*.log").Single();
        var content = File.ReadAllText(log);
        Equal(false, content.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase));
        Equal(false, content.Contains(profile, StringComparison.OrdinalIgnoreCase));
        Equal(false, content.Contains(directory, StringComparison.OrdinalIgnoreCase));
        Equal(true, content.Contains("<user>", StringComparison.Ordinal));
        Equal(true, content.Contains("<data-directory>", StringComparison.Ordinal));
    });
}

static void ReadsLocalPrecisionTouchpad()
{
    WithWindowsServices((logger, _) =>
    {
        var touchpad = new PrecisionTouchpadController(logger);
        Equal(true, touchpad.IsSupported);
        Console.WriteLine($"      触控板当前状态: {(touchpad.IsEnabled ? "启用" : "禁用")}");
    });
}

static void ReadsLocalPrecisionTouchpadHidCapabilities()
{
    var capabilities = new PrecisionTouchpadHidDevice().InspectCapabilities();
    Equal(true, capabilities.Count > 0);
    foreach (var capability in capabilities)
    {
        Console.WriteLine(
            $"      PTP HID: {capability.InstanceId} | featureLength={capability.FeatureReportLength} | " +
            $"readWrite={capability.CanOpenReadWrite} | surfaceSwitch={capability.HasSurfaceSwitch}");
        foreach (var value in capability.FeatureValueUsages)
        {
            Console.WriteLine($"      value: {value}");
        }

        foreach (var button in capability.FeatureButtonUsages)
        {
            Console.WriteLine($"      button: {button}");
        }
    }
}

static void EnumeratesLocalMouseDevices()
{
    WithWindowsServices((logger, _) =>
    {
        var scanner = new WindowsMouseDeviceScanner(logger);
        var candidates = scanner.ScanCandidatesForDiagnostics();
        Console.WriteLine($"      鼠标接口候选数量: {candidates.Count}");
        foreach (var candidate in candidates)
        {
            Console.WriteLine($"      ? {candidate.FriendlyName} | removable={candidate.IsRemovable}");
            Console.WriteLine($"        {candidate.InstanceId}");
            foreach (var ancestor in candidate.AncestorInstanceIds)
            {
                Console.WriteLine($"        <- {ancestor}");
            }
        }

        var devices = scanner.Scan();
        Console.WriteLine($"      外接鼠标数量: {devices.Count}");
        foreach (var device in devices)
        {
            Console.WriteLine($"      - {device.Name} | {device.Bus} | {device.Id}");
        }
    });
}

static void WithWindowsServices(Action<AppLogger, string> action)
{
    var directory = Path.Combine(Path.GetTempPath(), $"PadSwitch.WindowsTests-{Guid.NewGuid():N}");
    try
    {
        var logger = new AppLogger(directory, null);
        action(logger, directory);
    }
    finally
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }
}

static FileInfo CreateFile(string root, string name, int bytes, DateTime lastWriteUtc)
{
    var path = Path.Combine(root, name);
    File.WriteAllBytes(path, new byte[bytes]);
    File.SetLastWriteTimeUtc(path, lastWriteUtc);
    return new FileInfo(path);
}

static MouseDeviceCandidate Candidate(string id, string name, IReadOnlyList<string> ancestors) =>
    new(id, name, name, "HID", ancestors, ancestors.LastOrDefault() ?? id, true);

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"期望 {expected}，实际 {actual}");
    }
}

static void NotNull<T>(T? value) where T : class
{
    if (value is null)
    {
        throw new InvalidOperationException("期望非 null 结果");
    }
}
