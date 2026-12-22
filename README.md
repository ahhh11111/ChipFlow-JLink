# 芯序 · ChipFlow

**简体中文** · [English](README.en.md)　｜　[使用指南](docs/guide.zh-CN.md) · [构建与测试](docs/build.zh-CN.md) · [所有版本](https://github.com/ahhh11111/ChipFlow-JLink/releases)

用一支 J-Link，按指定顺序给多片单片机烧录不同的固件。提前排好文件和型号，每烧完一片，芯序就会响铃、显示下一片要用的型号和固件，等你换片确认。

**[下载中文版 · Windows x64](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64-zh-CN.zip)**　·　[Download in English](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64-en.zip)　·　[SHA-256 校验值](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/SHA256SUMS.txt)

![芯序主界面。左侧按烧录顺序排列固件，右侧配置选中行的型号与地址，底部提示接入第一片。](docs/images/queue.zh-CN.png)

## 跑完第一轮

1. 在 64 位 Windows 10 或 11 上安装 [SEGGER J-Link 软件包](https://www.segger.com/downloads/jlink/)，确保有 .NET Framework 4.8。解压中文版，双击 **ChipFlow.exe**。
2. 拖入固件，按工装上实际换片的顺序排列。**一行对应一片**。同一份固件需要烧两片时，在行末菜单里选择 **复制为下一片**。
3. 选 **统一型号** 或 **逐片设置**。点型号按钮打开 SEGGER 原厂选型窗口，或用 **快速查找** 搜索本机设备库。核对调试接口、速度和 BIN 起始地址。
4. 点 **保存流程**。打开右下角的 **演练模式**，先走一遍顺序。演练检查配置和固件副本，不写入目标芯片。
5. 关闭演练，接入第一片，点 **开始烧录** 并确认。单片成功后，按工装要求换片，再点 **已换片，继续**。

> [!IMPORTANT]
> 换片由操作员确认。软件无法判断是否真的换了芯片。点击继续会立即写入下一份固件。听到失败提示音时，请留在当前片查看日志。

## 可以保存什么

| 操作 | 行为 |
| --- | --- |
| 马上换一批同型号的板子 | 统一配置型号。首片成功后锁定统一型号，整轮完成可再来一轮。 |
| 一套产品包含不同单片机 | 逐行选型号，给每个 BIN 单独设地址。切换模式会保留各行的选择。 |
| 下次复用或换电脑 | 流程库保留固件副本和配置。导出 `.xflow`，在另一台电脑导入并保存。 |
| 写入失败或中断 | 保留当前项和完成数，人工核实后再重试。重启不会自动写入。 |

支持 HEX、BIN、ELF 和 S-Record，提供 SWD 和 JTAG 接口。BIN 自动建议的地址来自设备库首个 Flash 区域，使用引导程序或分区时请按实际链接地址修改。

## 验证范围

已在 Windows 上测试本机设备库读取、原厂选型窗口、USB 探针枚举和双语界面。命令行写入路径通过模拟 Commander 测试，**尚未完成真实目标板写入验证**。批量使用前，请先用已知固件和测试板验证首片。

[故障排查与日志](docs/guide.zh-CN.md#故障排查) · [提交问题](https://github.com/ahhh11111/ChipFlow-JLink/issues/new/choose)

芯序是独立工具，原厂驱动、DLL 和设备库由用户安装的 SEGGER 软件包提供。仓库和发行包均不包含这些文件。
