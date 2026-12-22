# Build and test

[Overview](../README.en.md) · [简体中文](build.zh-CN.md)

Open PowerShell at the repository root on 64-bit Windows. The script uses the C# compiler and WPF assemblies included with .NET Framework 4.8. Building the desktop app requires no SEGGER installation or NuGet downloads.

~~~powershell
.\build.ps1
~~~

The build produces `bin\ChipFlow.exe` with both languages embedded. Add Chinese and English text together in `src/Locales/Strings.cs`.

## Checks

Install the [J-Link software package](https://www.segger.com/downloads/jlink/) before running these checks. UI tests require an interactive Windows desktop.

~~~powershell
.\build.ps1 -Tests -UiTests
.\build.ps1 -PickerTest
~~~

- Core tests read the installed catalog and enumerate USB probes. A test double exercises the program arguments, staged firmware, failures and recovery. No programming commands are sent to target hardware.
- The UI suite runs twice with the same executable, testing the Chinese default and a saved English preference. It checks window edges, model field borders at 100% to 200% scale, direct starts, finite and continuous runs, swaps between cycles, reset recovery, SWD speed tests, readback mismatch handling, separate connection and transfer rates and rollback on cancellation, language switching, workflow persistence, duplication, import, deletion, custom starting rows, automatic and manual swaps, pause, resume and errors. A test double handles writes. Screenshots are under `bin\screenshots` by language.
- The last command opens the native SEGGER dialog separately. Select a model or cancel and inspect the result in the console.

## Source map

| File | Responsibility |
| --- | --- |
| `src/Core.cs` | Workflows, progress, SHA-256 fingerprints, local copies and packages |
| `src/DevicePicker.cs` | Native device selection through the installed SEGGER DLL |
| `src/Engine.cs` | Device catalog, USB probes, command files, process execution and result handling |
| `src/SwdClock.cs` | SWD speed tests, pre-download comparisons and local speed records |
| `src/SwapDetector.cs`, `src/AutoSwap.cs` | VTref sampling on the selected probe, debounce, power transitions and pause handling |
| `src/Cycles.cs` | Finite cycle counts, continuous mode and workflow updates |
| `src/Retry.cs` | Retry countdown, probe and supply checks, cancellation |
| `src/Controller.cs` | Sequential writes, retries, status, progress and sounds |
| `src/MainShell.cs`, `src/QueueView.cs`, `src/Flows.cs` | Main window, queue and workflow library |

When upgrading Commander, test `Commander.Interpret` against sanitized success and failure logs. Check both languages and validate writing, verification, reset and swap order with known test boards before production use. Keep firmware, workflow packages, unredacted logs and SEGGER binaries out of commits.
