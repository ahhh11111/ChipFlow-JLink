# ChipFlow user guide

[Overview](../README.en.md) · [简体中文](guide.zh-CN.md) · [Download ChipFlow](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64.zip)

## Before you start

Use 64-bit Windows 10 or 11 with .NET Framework 4.8. Install the [SEGGER J-Link software and driver package](https://www.segger.com/downloads/jlink/). Extract the release ZIP and open **ChipFlow.exe**. On first launch the interface is in Simplified Chinese. Click **EN** in the top-right corner to switch to English immediately. Select **中文** to switch back. ChipFlow remembers your choice on this PC.

Switching languages preserves the queue, selection and swap progress. Filenames, workflow names and historical logs keep their original text. Language controls are disabled during file transfers, programming and swap detection.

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

## Choose a starting chip

- For a full batch, connect the first chip following your fixture procedure and click **Start flashing**.
- To start partway through, connect the intended chip, select its row and click **Start at chip N** below the queue. You can also choose **… → Start here** on a row. Selecting a row alone leaves the starting point unchanged.
- Check the file, model, address, interface and probe. Click **Flash now** to start. Cancelling preserves existing progress. Keep power and connections stable during writes.

## Cycles

In **Flash settings**, enter a value under **Cycles** or use **− / +** or the up and down arrow keys. Values range from 1 to 9999. The default is 1, including for older workflows. Each workflow and its exported package retain the count.

| Queue | Starting row | Cycles | Order | Total chips |
| --- | --- | --- | --- | --- |
| A, B, C | 1 | 2 | A → B → C → A → B → C | 6 |
| A, B, C | 2 | 2 | B → C → B → C | 4 |
| A | 1 | 3 | A → A → A | 3 |

Each cycle starts at the chosen row and skips all earlier rows. Check the range, cycles and total in the confirmation dialog. During a batch, the count is locked. The status panel shows the current cycle and the number of chips programmed across all cycles. End the batch before changing the count.

**Swap chips between cycles**, even for a single firmware file. In automatic mode, the app waits for a fresh power drop and stable return. In manual mode, it waits for **Chip swapped · Go**. Programming stops after the last cycle. A failed write stays on the same chip and cycle until it succeeds. Restarting restores the cycle and position and waits for your input.

![Two cycles starting at row 05. After the first two chips, swap before returning to row 05.](images/cycles.en.png)

## Detect swaps

**Auto-flash after swap** defaults to on. ChipFlow remembers the setting on this computer. Check the files and models for all remaining rows before starting. Live target voltage appears below the queue while waiting.

1. After the success chime and **Remove chip 01** prompt, check the next model and file. Keep J-Link connected via USB. Follow your fixture procedure to power down the target and remove the chip.

![Live target voltage appears below the queue. The status panel shows the next model and file.](images/waiting.en.png)

2. Wait for **Insert chip 02**, install the next chip and restore target power according to your fixture procedure. Stable power starts the next write. Take as long as you need between chips.

![After a sustained voltage drop, the prompt changes to the next chip.](images/insert.en.png)

> [!WARNING]
> ChipFlow senses power changes and cannot identify a physical chip. **Power cycling the same chip can overwrite it with the next file.** Pause before troubleshooting power, adjusting contacts or reinserting a chip. If VTref is fixed, remains high during swaps or power is unreliable, turn off automatic detection. Check each swap before clicking **Chip swapped · Go**.

ChipFlow uses [ShowHWStatus](https://kb.segger.com/J-Link_Commander#ShowHWStatus) on the selected probe to read [VTref](https://kb.segger.com/VTref). It requires at least three samples at or below 0.30 V spanning at least 0.45 seconds. It then requires at least four samples between 1.20 and 5.50 V over at least 0.90 seconds with at most 0.12 V of variation. These are detection thresholds. Follow your hardware specifications for supply settings. The app rechecks the probe and voltage before an automatic write.

## Pause and resume

- Use **Pause auto-flash** while waiting or **Pause after chip** during programming. Opening the log while monitoring also pauses detection.
- Click **Resume auto-flash**. Choose **Watch for swap** before removing the old chip. If the next chip is already in place, check the details and choose **Flash now** to start it immediately. Subsequent swaps are automatic.
- To change the starting point, pause and choose **… → Start here** on the intended row. Earlier rows are marked **Skipped**. For one cycle, starting at chip five of six gives a final count of 2/2.
- After a failed or uncertain write, inspect the chip and log before retrying. Restarting the app restores progress and waits for input. To reorder the queue, use **End batch** while paused or after a failure. Firmware copies and logs are retained.

![Starting at chip 05 in a six-chip queue gives a final count of two flashed chips.](images/partial.en.png)

| Sound | What to do |
| --- | --- |
| Two rising notes | The chip succeeded. Follow the on-screen prompt for removal, setup or pause. |
| Four rising notes | The batch is complete. **New batch** resets progress, keeps the cycle count and waits for you to start. |
| Three descending notes | Programming or detection failed, or the result is unclear. Inspect the chip and log before continuing. |

Preview sounds in Settings or mute them using the speaker button. Follow the on-screen status.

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
| Still asked to remove the previous chip | Check VTref below the queue. If the new chip is already in place, pause, verify the chip and use **Resume auto-flash → Flash now**. Use manual confirmation if VTref never drops. |
| Connection failed | Check target power, VTref, wiring, chip model, interface, probe serial number and speed. Close other debuggers using the probe. |
| Write unconfirmed | Open **Flash log**. Check the Commander exit status and full output, then inspect the chip before retrying. The default timeout is 180 seconds and can be adjusted in Settings. A timeout stops Commander and may leave the chip partially written. |
| Sharing logs | **Open log folder** shows daily logs. Remove serial numbers, filenames, local paths and sensitive firmware details before reporting an issue. |

Programming uses [SEGGER Commander’s LoadFile command](https://kb.segger.com/J-Link_Commander#LoadFile) and its default verification. ChipFlow does not issue a separate full-chip erase. Validate a test board first if bootloader, calibration or other data must be preserved. Tests included real catalog, probe and voltage reads. Power transitions and writes used a test double. The complete physical swap and programming sequence remains unverified.

Shortcuts include `Ctrl+I` to add files, `Ctrl+O` for the library, `Ctrl+N` for a new workflow and `Ctrl+L` for the log. With the queue focused, use `Alt+↑/↓` to reorder and `Delete` to remove a row.
