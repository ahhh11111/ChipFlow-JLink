# 构建与测试

[首页](../README.md) · [English](build.en.md)

在 64 位 Windows 的 PowerShell 中进入仓库根目录。脚本使用 .NET Framework 4.8 自带的 C# 编译器及 WPF 库。只构建桌面程序无需安装 SEGGER 工具或下载 NuGet 包。

~~~powershell
.\build.ps1
.\build.ps1 -Language en
~~~

默认输出为 `bin\zh-CN\ChipFlow.exe`。英文版位于 `bin\en\ChipFlow.exe`。两者共用代码，分别编译 `src/Locales` 中的对应资源。新增界面文本时，请同步维护两份资源。

## 验证

安装 [J-Link 软件包](https://www.segger.com/downloads/jlink/) 后可执行下列测试。窗口测试需要 Windows 交互式桌面。

~~~powershell
.\build.ps1 -Tests -UiTests
.\build.ps1 -Language en -Tests -UiTests
.\build.ps1 -PickerTest
~~~

- 核心测试读取真实设备库、枚举探针，用测试替身检查烧录参数、文件暂存、失败和中断处理。不会向目标硬件发出编程命令。
- 界面测试用临时目录和示例数据，检查队列编辑、流程切换、首次写入确认、换片等待和音频文件加载。写入请求只交给测试程序处理。截图写入对应语言的输出目录。
- 最后一条命令单独打开 SEGGER 选型窗口。选择型号或取消，检查控制台返回值。

## 代码索引

| 文件 | 职责 |
| --- | --- |
| `src/Core.cs` | 流程、进度、SHA-256 指纹、本地副本和流程包 |
| `src/DevicePicker.cs` | 调用已安装的 SEGGER DLL 原厂选型接口 |
| `src/Engine.cs` | 设备库、USB 探针、命令文件、进程及写入结果判定 |
| `src/Controller.cs` | 手动换片、重试、状态、进度和提示音 |
| `src/MainShell.cs`、`src/QueueView.cs`、`src/Flows.cs` | 主窗口、固件队列、流程管理 |

升级 Commander 时，请先用已脱敏的成功及失败输出验证 `Commander.Interpret`。发布前分别检查两种语言，使用已知测试板核实写入、校验、复位及换片顺序。请勿提交固件、导出的流程包、未脱敏日志或 SEGGER 的二进制文件。
