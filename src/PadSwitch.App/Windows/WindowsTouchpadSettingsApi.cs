using System.Runtime.InteropServices;

namespace PadSwitch.App.Windows;

/// <summary>
/// 调用 Windows“设置”应用自身使用的触控板设置代理。
/// </summary>
/// <remarks>
/// <para>
/// 仅修改 <c>PrecisionTouchPad\Status\Enabled</c> 注册表值，无法让部分精确式触控板
/// 立即停止上报输入。Windows 设置中的“触摸板”主开关会通过
/// <c>SystemSettings.DataModel.SettingsDatabase</c> 取得对应 Setting，再调用它的
/// <c>GetValue("Value")</c>/<c>SetValue("Value", ...)</c>。本类复用同一条当前用户设置
/// 通道，因此不禁用 PnP 设备、不需要管理员权限，也不会猜测厂商 HID 报告。
/// </para>
/// <para>
/// 这些接口未作为公开 .NET API 提供，所以所有运行时类、接口 IID 和 ABI 槽位都在调用
/// 前通过 QueryInterface 验证。任一步失败都会抛出异常，由上层将设备判定为不受支持，
/// 绝不能在界面上假装切换成功。
/// </para>
/// </remarks>
internal sealed class WindowsTouchpadSettingsApi
{
    private const string SettingsDatabaseClass = "SystemSettings.DataModel.SettingsDatabase";
    private const string PropertyValueClass = "Windows.Foundation.PropertyValue";
    private const string TouchpadSettingId = "SystemSettings_Input_Touch_EnableTouchPad";
    private const string ValuePropertyName = "Value";

    private const int RpcEChangedMode = unchecked((int)0x80010106);
    private const uint RoInitSingleThreaded = 0;

    // Windows 10/11 注册的 ISettingsDatabase、ISettingItem 以及公开的
    // Windows.Foundation.IPropertyValue/IPropertyValueStatics 接口。
    private static readonly Guid SettingsDatabaseInterfaceId =
        new("D68A97B7-4F47-4CB6-9E1F-A01C1232F755");
    private static readonly Guid SettingItemInterfaceId =
        new("40C037CC-D8BF-489E-8697-D66BAA3221BF");
    private static readonly Guid PropertyValueInterfaceId =
        new("4BD682DD-7554-40E9-9A9B-82654EDE7E62");
    private static readonly Guid PropertyValueStaticsInterfaceId =
        new("629BDBC8-D932-4FF4-96B9-8D96C5C1E858");

    // ISettingsDatabase::GetSetting 是该接口的第一个方法。
    private const int GetSettingSlot = 6;

    // ISettingItem 在 IInspectable 的 6 个基础槽位之后依次包含状态属性及操作。
    // Windows 10/11 当前 ABI 中 GetValue/SetValue 分别位于 13、14。
    private const int GetValueSlot = 13;
    private const int SetValueSlot = 14;

    // IPropertyValue::GetBoolean 是第 13 个自有方法；IPropertyValueStatics::CreateBoolean
    // 是第 12 个自有方法。加上 IInspectable 的 6 个基础槽位后得到以下索引。
    private const int GetBooleanSlot = 18;
    private const int CreateBooleanSlot = 17;

    public bool GetEnabled()
    {
        using var runtime = new WindowsRuntimeScope();
        using var databaseClass = HString.Create(SettingsDatabaseClass);
        using var settingId = HString.Create(TouchpadSettingId);
        using var propertyName = HString.Create(ValuePropertyName);

        using var database = ComReference.Activate(databaseClass.Value);
        using var databaseInterface = database.QueryInterface(SettingsDatabaseInterfaceId);
        using var settingItem = GetSetting(databaseInterface, settingId.Value);
        using var settingInterface = settingItem.QueryInterface(SettingItemInterfaceId);
        using var value = GetValue(settingInterface, propertyName.Value);
        using var propertyValue = value.QueryInterface(PropertyValueInterfaceId);

        var getBoolean = GetVtableDelegate<GetBooleanDelegate>(propertyValue.Value, GetBooleanSlot);
        ThrowIfFailed(getBoolean(propertyValue.Value, out var enabled));
        return enabled != 0;
    }

    public void SetEnabled(bool enabled)
    {
        using var runtime = new WindowsRuntimeScope();
        using var databaseClass = HString.Create(SettingsDatabaseClass);
        using var propertyValueClass = HString.Create(PropertyValueClass);
        using var settingId = HString.Create(TouchpadSettingId);
        using var propertyName = HString.Create(ValuePropertyName);

        using var database = ComReference.Activate(databaseClass.Value);
        using var databaseInterface = database.QueryInterface(SettingsDatabaseInterfaceId);
        using var settingItem = GetSetting(databaseInterface, settingId.Value);
        using var settingInterface = settingItem.QueryInterface(SettingItemInterfaceId);
        using var booleanValue = CreateBoolean(propertyValueClass.Value, enabled);

        var setValue = GetVtableDelegate<SetValueDelegate>(settingInterface.Value, SetValueSlot);
        ThrowIfFailed(setValue(settingInterface.Value, propertyName.Value, booleanValue.Value));
    }

    private static ComReference GetSetting(ComReference database, IntPtr settingId)
    {
        var getSetting = GetVtableDelegate<GetSettingDelegate>(database.Value, GetSettingSlot);
        ThrowIfFailed(getSetting(database.Value, settingId, out var setting));
        return ComReference.TakeOwnership(setting, "Windows 未返回触控板 Setting");
    }

    private static ComReference GetValue(ComReference setting, IntPtr propertyName)
    {
        var getValue = GetVtableDelegate<GetValueDelegate>(setting.Value, GetValueSlot);
        ThrowIfFailed(getValue(setting.Value, propertyName, out var value));
        return ComReference.TakeOwnership(value, "Windows 未返回触控板当前值");
    }

    private static ComReference CreateBoolean(IntPtr propertyValueClass, bool value)
    {
        var interfaceId = PropertyValueStaticsInterfaceId;
        ThrowIfFailed(NativeMethods.RoGetActivationFactory(
            propertyValueClass,
            ref interfaceId,
            out var factoryPointer));
        using var factory = ComReference.TakeOwnership(factoryPointer, "无法创建 PropertyValue 工厂");

        var createBoolean = GetVtableDelegate<CreateBooleanDelegate>(factory.Value, CreateBooleanSlot);
        ThrowIfFailed(createBoolean(factory.Value, value ? (byte)1 : (byte)0, out var propertyValue));
        return ComReference.TakeOwnership(propertyValue, "Windows 未创建布尔设置值");
    }

    private static TDelegate GetVtableDelegate<TDelegate>(IntPtr instance, int slot)
        where TDelegate : Delegate
    {
        var vtable = Marshal.ReadIntPtr(instance);
        var method = Marshal.ReadIntPtr(vtable, slot * IntPtr.Size);
        if (method == IntPtr.Zero)
        {
            throw new NotSupportedException("Windows 触控板设置接口缺少所需方法");
        }

        return Marshal.GetDelegateForFunctionPointer<TDelegate>(method);
    }

    private static void ThrowIfFailed(int hResult)
    {
        if (hResult < 0)
        {
            Marshal.ThrowExceptionForHR(hResult);
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int GetSettingDelegate(IntPtr self, IntPtr settingId, out IntPtr setting);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int GetValueDelegate(IntPtr self, IntPtr propertyName, out IntPtr value);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int SetValueDelegate(IntPtr self, IntPtr propertyName, IntPtr value);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int GetBooleanDelegate(IntPtr self, out byte value);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int CreateBooleanDelegate(IntPtr self, byte value, out IntPtr propertyValue);

    /// <summary>平衡本线程由 PadSwitch 成功执行的 RoInitialize 调用。</summary>
    private sealed class WindowsRuntimeScope : IDisposable
    {
        private readonly bool _mustUninitialize;

        public WindowsRuntimeScope()
        {
            var result = NativeMethods.RoInitialize(RoInitSingleThreaded);
            if (result == RpcEChangedMode)
            {
                // WPF/WinForms 可能已经用兼容的 COM 模式初始化当前线程。此时不可再次
                // RoUninitialize，但已初始化的线程仍可调用 WinRT 激活 API。
                return;
            }

            ThrowIfFailed(result);
            _mustUninitialize = true;
        }

        public void Dispose()
        {
            if (_mustUninitialize)
            {
                NativeMethods.RoUninitialize();
            }
        }
    }

    /// <summary>拥有一个 Windows Runtime HSTRING，并保证退出作用域时释放。</summary>
    private sealed class HString : IDisposable
    {
        private HString(IntPtr value) => Value = value;

        public IntPtr Value { get; }

        public static HString Create(string text)
        {
            ThrowIfFailed(NativeMethods.WindowsCreateString(text, text.Length, out var value));
            return new HString(value);
        }

        public void Dispose()
        {
            if (Value != IntPtr.Zero)
            {
                _ = NativeMethods.WindowsDeleteString(Value);
            }
        }
    }

    /// <summary>拥有一个 COM/WinRT 接口引用，并保证恰好 Release 一次。</summary>
    private sealed class ComReference : IDisposable
    {
        private ComReference(IntPtr value) => Value = value;

        public IntPtr Value { get; }

        public static ComReference Activate(IntPtr runtimeClass)
        {
            ThrowIfFailed(NativeMethods.RoActivateInstance(runtimeClass, out var instance));
            return TakeOwnership(instance, "Windows 未创建设置数据库");
        }

        public static ComReference TakeOwnership(IntPtr value, string error)
        {
            if (value == IntPtr.Zero)
            {
                throw new NotSupportedException(error);
            }

            return new ComReference(value);
        }

        public ComReference QueryInterface(Guid interfaceId)
        {
            ThrowIfFailed(Marshal.QueryInterface(Value, ref interfaceId, out var result));
            return TakeOwnership(result, "Windows 触控板设置接口不可用");
        }

        public void Dispose()
        {
            if (Value != IntPtr.Zero)
            {
                _ = Marshal.Release(Value);
            }
        }
    }
}
