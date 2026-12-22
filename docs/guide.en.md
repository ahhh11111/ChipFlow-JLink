# ChipFlow user guide

[Overview](../README.en.md) · [简体中文](guide.zh-CN.md) · [Download ChipFlow](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64.zip)

## Before you start

Use 64-bit Windows 10 or 11 with .NET Framework 4.8. Install the [SEGGER J-Link software and driver package](https://www.segger.com/downloads/jlink/). Extract the release ZIP and open **ChipFlow.exe**. On first launch the interface is in Simplified Chinese. Click **EN** in the top-right corner to switch to English immediately. Select **中文** to switch back. ChipFlow remembers your choice on this PC.

Switching languages preserves the queue, selection and swap progress. Filenames, workflow names and historical logs keep their original text. Language controls are disabled during file transfers and programming.

A probe name in the header means the probe was found on USB. Check target power and wiring separately. Click the probe name to rescan. If several probes are connected, choose the correct serial number in **Settings**.

## Prepare the queue

1. Click **New**. Drop files into the window or choose multiple files with **Add files**. Each row represents one chip. Processing starts at the top.
2. Drag rows or use the arrow buttons to reorder them. The row menu lets you replace, duplicate or remove a file.
3. Use **One model** for identical chips or **Per chip** for a mixed batch. You can choose a model when its row comes up. A missing model pauses the sequence.
4. Click the model field to open SEGGER’s native device picker. **Quick search** searches your installed catalog by model, alias, manufacturer or core and shows recent selections first.

![The second row is selected for editing. The status panel identifies the first chip to connect.](images/queue.en.png)

## Check addresses and connection settings

| Format | Address handling |
| --- | --- |
| BIN | The suggested start address comes from the device’s first flash region. Check it against the hexadecimal link address, especially with bootloaders, partitions or external flash. |
| HEX, ELF and S-Record | The file contains addresses. Check that the image is intended for the selected target. |

A custom BIN address persists when you switch models or replace one BIN with another. Review it again after either change. Clear the field and move focus away, or click the reset icon to restore the device default. ChipFlow checks BIN bounds when flash region data is available.

The default interface is SWD at 4000 kHz. JTAG is also supported. **Run after flashing** defaults to on. Turning it off requests reset and halt. Interface, speed and run settings apply to the whole workflow.

![Quick search reads the installed J-Link device catalog.](images/models.en.png)

## Flash and swap chips

Connect the first chip following your fixture procedure. Click **Start flashing**, review the file, model, address, interface and probe, then click **Flash now**. Keep power and connections stable during the write.

![After the first success, ChipFlow shows the second chip and waits for the operator to confirm the swap.](images/waiting.en.png)

| Sound | What to do |
| --- | --- |
| Two rising notes | The current chip succeeded. Wait for the swap prompt, follow your fixture’s power and swap procedure, then check the next model and file. |
| Four rising notes | The batch is complete. Remove the last chip. **New batch** resets progress and waits for you to start. |
| Three descending notes | The write failed or its result is unclear. Inspect the current chip and log before retrying. |

> [!WARNING]
> **Chip swapped · Go** starts the next write immediately. ChipFlow cannot detect a physical swap or check a printed part number. Continuing with the previous chip still connected can overwrite it.

Preview sounds in Settings or mute them using the speaker button. Follow the on-screen status. The shared model locks after the first successful write. To change queue order, use **End batch** while waiting or after a failure. Firmware copies and logs are retained.

## Reuse, transfer and resume

A new workflow appears in the **Library** when you add firmware or change a setting. It takes the first filename without its extension, or the name “New workflow” if you start with settings. ChipFlow adds a number when a name is taken. Choose **… → Rename** to change the name.

Changes to the queue, models, BIN addresses, interface, speed and run options update the current workflow immediately. To keep the original, choose **… → Duplicate workflow** before editing. ChipFlow keeps a local copy of each file. Moving or rebuilding the original leaves that copy unchanged. Choose **Replace file** to use a new revision, then check the settings.

![Find a workflow by name or model in the library.](images/flows.en.png)

- Use the **Library** to find, open or delete workflows. Reopening a workflow prepares the first row. Deleting the active workflow clears the workspace.
- **Export package** writes settings and firmware into an `.xflow` file. Import it on the other PC to add it to the library. Keep packages containing private firmware out of public issues.
- Restarting the app restores the workspace and progress and waits for input. If the previous write was interrupted, inspect the chip before proceeding.
- Local files are under `%LOCALAPPDATA%\XinXu\ChipFlow`. Limits are 1,000 rows per workflow, 512 MB per file and 4 GB of unique firmware data per package.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Missing SEGGER tools | Select `JLink.exe` in Settings. Keep the full installation together, including its matching `JLink_x64.dll` and GUI tools. |
| Connection failed | Check target power, VTref, wiring, chip model, interface, probe serial number and speed. Close other debuggers using the probe. |
| Write unconfirmed | Open **Flash log**. Check the Commander exit status and full output, then inspect the chip before retrying. The default timeout is 180 seconds and can be adjusted in Settings. A timeout stops Commander and may leave the chip partially written. |
| Sharing logs | **Open log folder** shows daily logs. Remove serial numbers, filenames, local paths and sensitive firmware details before reporting an issue. |

Programming uses [SEGGER Commander’s LoadFile command](https://kb.segger.com/J-Link_Commander#LoadFile) and its default verification. ChipFlow does not issue a separate full-chip erase. Validate a test board first if bootloader, calibration or other data must be preserved. The catalog, probe enumeration and simulated write path have been tested. Physical target flashing remains unverified.

Shortcuts include `Ctrl+I` to add files, `Ctrl+O` for the library, `Ctrl+N` for a new workflow and `Ctrl+L` for the log. With the queue focused, use `Alt+↑/↓` to reorder and `Delete` to remove a row.
