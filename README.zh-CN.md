# PadSwitch（触板切换）

PadSwitch 是一款 Windows 系统托盘软件：检测到外接鼠标时自动禁用 Windows 精确式触控板，最后一只外接鼠标移除后自动重新启用触控板。

软件完全离线运行，不收集遥测数据，不需要管理员权限。

## 功能

- 支持 USB 有线鼠标、2.4G USB 接收器无线鼠标和蓝牙鼠标。
- 忽略内置指点杆、触摸屏、手写笔、精确式触控板、键盘辅助 HID 集合、远程桌面设备和常见虚拟输入设备。
- 误识别时可在设备行选择“不是鼠标”；纠错结果保存在本机，设置页支持单个恢复或恢复全部。
- 支持多鼠标：只要仍有一只外接鼠标，触控板就保持禁用。
- 电脑从睡眠或休眠恢复后重新检测设备。
- 暂停自动切换或退出软件时，恢复由 PadSwitch 禁用的触控板。
- 软件异常结束时，下次启动会先执行触控板恢复。
- 提供系统托盘菜单和简洁的中英文仪表盘。
- 支持跟随系统、浅色和深色主题。
- 首次运行后默认开机自启，后续登录时静默进入系统托盘。
- 触控板状态变化时发送桌面通知，默认开启。
- 诊断日志仅保存在本机，默认脱敏，保留 30 天且总大小不超过 20 MB。
- 提供带二次确认的一键清理与删除功能，不会递归删除用户选择的父目录。

## 兼容范围

- Windows 10 1607 及以上版本、Windows 11
- x64 常见笔记本
- 仅支持 Windows 精确式触控板（Precision Touchpad）
- 每台电脑仅支持一个主要 Windows 账户；配置和自启只对运行软件的账户生效

遇到厂商定制的非标准触控板时，PadSwitch 会在启动时提示不受支持，并提供“退出”或“退出并清理和删除 PadSwitch”。

## 真机验证说明

PadSwitch 1.0.0 已在联想 83JJ、Windows 11 家庭中文版 24H2（内部版本 26100.6584）上，使用 Logitech G102 LIGHTSYNC USB 有线鼠标完成真机测试。

USB 接收器和蓝牙鼠标已按 Windows 标准设备接口实现并通过分类测试，但**尚未使用对应的鼠标硬件完成真机实验**。在真实硬件验证完成前，二次创作的说明文档也必须保留这一限制。

部分键盘即使没有鼠标，也会额外发布辅助 HID 鼠标集合。PadSwitch 会忽略高编号辅助 Collection，以及友好名称明确包含 Keyboard/键盘的接口；该规则已使用测试电脑上的 `VID_3554&PID_FA09` 2.4G 键盘接收器和 `VID_258A&PID_010C` USB 直连 Gaming Keyboard 验证。仪表盘还允许用户把其他误识别项标记为“不是鼠标”，之后可在设置中按设备单独恢复或恢复全部。

## 使用方法

1. 从发布页面下载 `PadSwitch.exe`。
2. 首次运行前，将它放在一个固定目录。
3. 双击即可运行；发布版不需要用户安装 .NET。
4. 首版没有代码签名。如果 SmartScreen 提示“Windows 已保护你的电脑”，请先确认文件来源，再选择“更多信息 → 仍要运行”。

第一次运行会打开仪表盘并默认开启“开机自启动”。以后登录 Windows 时，PadSwitch 会静默进入通知区域。

如果移动了 `PadSwitch.exe`，旧自启项仍指向原位置。请打开设置，先关闭、再重新开启“开机自启动”。

## 自动切换规则

- 软件只在启动、系统唤醒、恢复自动切换或外接鼠标集合真正变化时调整触控板。
- 用户在 Windows 设置中手动修改触控板后，PadSwitch 不会持续强制覆盖；下一次真实的鼠标连接/断开事件或软件重启时才重新应用规则。
- 点击“暂停”会立即启用此前由 PadSwitch 禁用的触控板；暂停状态不会保留到下次启动。
- “不是鼠标”只修改当前 Windows 账户中的 PadSwitch 纠错列表，不会卸载或禁用设备。纠错键按硬件型号和复合接口保存，换 USB 端口后仍然生效。
- 关闭仪表盘时可以选择隐藏到托盘或直接退出，并可以记住选择；之后可在设置中改回“每次询问”。
- 直接退出软件不会关闭开机自启，需要在设置中主动关闭自启开关。

## 隐私与存储

PadSwitch 不建立任何网络连接。配置默认保存在 `%LocalAppData%\PadSwitch`。日志默认保存在 `%LocalAppData%\PadSwitch\PadSwitch Logs`；用户可以修改日志父目录，软件始终在其中创建独立的 `PadSwitch Logs` 子目录。

导出的诊断日志会隐藏当前 Windows 用户名和用户目录，不显示设备序列号。

## 安全删除

打开“关于 → 清理并删除 PadSwitch”，二次确认后软件会：

1. 恢复由 PadSwitch 禁用的触控板。
2. 删除当前账户的开机自启项。
3. 只删除已知名称的配置文件。
4. 只删除带 PadSwitch 专用标记目录中的 `padswitch-*.log`。
5. 退出后尝试删除当前正在运行的程序文件。

如果程序文件被安全软件阻止删除，资源管理器会打开并选中该文件。软件不会递归删除未知文件，也不会删除自定义日志位置的父目录。

## 构建和测试

需要 Windows 10/11 x64、.NET 8 SDK 和 PowerShell。

离线构建并运行测试：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

发布无需安装 .NET 的单文件版本：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish.ps1
```

发布步骤只会从 NuGet.org 获取微软官方 .NET Windows 运行时包；生成的软件运行时仍然完全离线。

## 查看源代码

可以用 Visual Studio 2022、JetBrains Rider，或安装 C# Dev Kit 的 VS Code 打开 `PadSwitch.sln`。

- `src/PadSwitch.Core`：可测试的自动切换策略、设置和鼠标分类规则
- `src/PadSwitch.App/Windows`：带详细注释的 Windows 设备与触控板接口
- `src/PadSwitch.App/Services`：自动化、托盘、日志、自启和安全清理
- `src/PadSwitch.App/MainWindow.xaml`：仪表盘界面布局
- `tests/PadSwitch.Tests`：离线自动测试和本机只读设备探测

执行流程见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

## 开源许可证与二创署名

Copyright 2026 CongNing-Shi。

本项目使用 Apache License 2.0。允许使用、修改和二次分发，但必须保留许可证、版权声明和 `NOTICE` 文件，明确标注原项目 PadSwitch 与原作者 CongNing-Shi，并附上原项目仓库链接；修改过的文件需要按许可证要求说明变更。不得删除或隐藏这些归属信息。

- GitHub 原项目地址：[https://github.com/wuhu0252/PadSwitch](https://github.com/wuhu0252/PadSwitch)
- Gitee 原项目地址：待仓库创建后补充
