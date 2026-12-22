# 构建与测试

[首页](../README.md) · [English](build.en.md)

在 64 位 Windows 的 PowerShell 中进入仓库根目录。脚本使用 .NET Framework 4.8 自带的 C# 编译器及 WPF 库。只构建桌面程序无需安装 SEGGER 工具或下载 NuGet 包。

~~~powershell
.\build.ps1
~~~

构建产物为 `bin\ChipFlow.exe`，同一个程序包含两种语言。界面文案集中在 `src/Locales/Strings.cs`，每个条目同时提供中文和英文。

## 验证

安装 [J-Link 软件包](https://www.segger.com/downloads/jlink/) 后可执行下列测试。窗口测试需要 Windows 交互式桌面。

~~~powershell
.\build.ps1 -Tests -UiTests
.\build.ps1 -PickerTest
~~~

- 核心测试读取真实设备库、枚举探针，用测试替身检查烧录参数、文件暂存、失败和中断处理。不会向目标硬件发出编程命令。
- 界面测试使用同一个程序分别验证默认中文和保存英文偏好的启动场景。覆盖窗口四边、型号框在 100% 至 200% 缩放下的显示、直接起烧、有限和无限循环、跨轮换片、复位恢复、SWD 测速、读回错误拦截、分别沿用连接与下载速度、取消后恢复、语言切换、流程修改与恢复、复制、导入、删除、从任意行起烧、自动和手动换片、暂停续烧及异常处理。写入请求只交给测试程序处理。截图保存在 `bin\screenshots` 下的语言子目录。
- 最后一条命令单独打开 SEGGER 选型窗口。选择型号或取消，检查控制台返回值。

## 代码索引

| 文件 | 职责 |
| --- | --- |
| `src/Core.cs` | 流程、进度、SHA-256 指纹、本地副本和流程包 |
| `src/DevicePicker.cs` | 调用已安装的 SEGGER DLL 原厂选型接口 |
| `src/Engine.cs` | 设备库、USB 探针、命令文件、进程及写入结果判定 |
| `src/SwdClock.cs` | SWD 测速、下载前读回比对和本机速度记录 |
| `src/SwapDetector.cs`, `src/AutoSwap.cs` | 读取指定探针的 VTref、过滤抖动、判断断电和稳定上电、处理暂停 |
| `src/Cycles.cs` | 有限轮数、无限循环与流程联动 |
| `src/Retry.cs` | 自动重试倒计时、探针与供电检查、中途取消 |
| `src/Controller.cs` | 顺序烧录、重试、状态、进度和提示音 |
| `src/MainShell.cs`、`src/QueueView.cs`、`src/Flows.cs` | 主窗口、固件队列、流程管理 |

升级 Commander 时，请先用已脱敏的成功及失败输出验证 `Commander.Interpret`。发布前分别检查两种语言，使用已知测试板核实写入、校验、复位及换片顺序。请勿提交固件、导出的流程包、未脱敏日志或 SEGGER 的二进制文件。
