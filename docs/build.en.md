# Build and test

[Overview](../README.en.md) · [简体中文](build.zh-CN.md)

Open PowerShell at the repository root on 64-bit Windows. The script uses the C# compiler and WPF assemblies included with .NET Framework 4.8. Building the desktop app requires no SEGGER installation or NuGet downloads.

~~~powershell
.\build.ps1
.\build.ps1 -Language en
~~~

The default Chinese build is `bin\zh-CN\ChipFlow.exe`. The English build is `bin\en\ChipFlow.exe`. Both use the same source with a separate resource file from `src/Locales`. Update both resource files when adding interface text.

## Checks

Install the [J-Link software package](https://www.segger.com/downloads/jlink/) before running these checks. UI tests require an interactive Windows desktop.

~~~powershell
.\build.ps1 -Tests -UiTests
.\build.ps1 -Language en -Tests -UiTests
.\build.ps1 -PickerTest
~~~

- Core tests read the installed catalog and enumerate USB probes. A test double exercises the program arguments, staged firmware, failures and recovery. No programming commands are sent to target hardware.
- UI tests use an isolated folder and sample data to check queue editing, switching workflows, first-write confirmation, manual swaps and audio loading. All writes go to a test double. Screenshots go in the language-specific output folder.
- The last command opens the native SEGGER dialog separately. Select a model or cancel and inspect the result in the console.

## Source map

| File | Responsibility |
| --- | --- |
| `src/Core.cs` | Workflows, progress, SHA-256 fingerprints, local copies and packages |
| `src/DevicePicker.cs` | Native device selection through the installed SEGGER DLL |
| `src/Engine.cs` | Device catalog, USB probes, command files, process execution and result handling |
| `src/Controller.cs` | Manual swaps, retries, status, progress and sounds |
| `src/MainShell.cs`, `src/QueueView.cs`, `src/Flows.cs` | Main window, queue and workflow library |

When upgrading Commander, test `Commander.Interpret` against sanitized success and failure logs. Check both languages and validate writing, verification, reset and swap order with known test boards before production use. Keep firmware, workflow packages, unredacted logs and SEGGER binaries out of commits.
