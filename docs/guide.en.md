# ChipFlow user guide

[Overview](../README.en.md) · [简体中文](guide.zh-CN.md) · [Download ChipFlow](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64.zip)

## Before you start

Use 64-bit Windows 10 or 11 with .NET Framework 4.8. Install the [SEGGER J-Link software and driver package](https://www.segger.com/downloads/jlink/). Extract the release ZIP and open **ChipFlow.exe**. On first launch the interface is in Simplified Chinese. Click **EN** in the top-right corner to switch to English immediately. Select **中文** to switch back. ChipFlow remembers your choice on this PC.

Switching languages preserves the queue, selection and swap progress. Filenames, workflow names and historical logs keep their original text. Language controls are disabled during file transfers, programming, retry countdowns and swap detection.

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

SWD is the default interface. JTAG is also supported. **Run after flashing** defaults to on. Turning it off requests reset and halt. Interface and run settings apply to the whole workflow.

![Quick search reads the installed J-Link device catalog.](images/models.en.png)

## Automatic SWD speed

New workflows enable **Auto** for SWD devices listed as Cortex-M in the installed catalog. Existing workflows retain their settings. To enable testing, click **Auto** beside the speed field. When the field shows **Test on start**, connect the board and start flashing as usual.

1. ChipFlow normally connects at 1000 kHz. It uses [J-Link Commander](https://kb.segger.com/J-Link_Commander) to read the core CPUID register and compares the result 32 times at each speed. The first mismatch ends the sweep. ChipFlow selects the highest consecutive passing step. The test may reset or briefly halt the core. It does not write firmware.
2. ChipFlow checks the selected speed eight times before each download. A failed check blocks that download. Only a successful write or a complete receipt for matching firmware saves the connection and download speeds locally for the workflow, model and probe. Subsequent chips skip the full test.
3. The field shows the requested download speed in kHz. Throughput also depends on wiring, the probe and flash programming time. After changing the fixture or wiring, select the relevant model and turn **Auto** off and back on to retest. Workflow packages carry the Auto setting. Measured speeds stay on this computer.

![The speed field displays the selected download rate for this model.](images/auto-ready.en.png)

Select a number in the speed field to switch to manual control. The manual speed applies to the whole workflow and defaults to 4000 kHz. JTAG and devices without a known Cortex-M core use manual settings.

## Choose a starting point

**Flashing starts immediately without a second prompt.** Check the file, model, address, interface, probe and cycle settings first. Keep power and connections stable during writes.

- For a full batch, connect the first chip following your fixture procedure and click **Start flashing**.
- To start partway through, connect the intended chip, select its row and click **Flash from chip N** below the queue. You can also choose **… → Flash from here** on a row. Selecting a row alone leaves the starting point unchanged.
- If you plug in the probe after opening ChipFlow, starting a write scans for it again. If several probes are connected, select one in Settings.

## Cycles

In **Flash setup**, enter 1 to 9999 under **Cycles** or use **− / +** or the up and down arrow keys. The default is 1. Select **∞** for **Unlimited**. Select it again to return to the previous finite count. The workflow and its exported package retain the setting. Older workflows set to 9999 still stop at 9999.

| Queue | Starting row | Cycles | Order | Total chips |
| --- | --- | --- | --- | --- |
| A, B, C | 1 | 2 | A → B → C → A → B → C | 6 |
| A, B, C | 2 | 2 | B → C → B → C | 4 |
| A | 1 | 3 | A → A → A | 3 |

Each cycle starts at the chosen row and skips earlier rows. The status panel shows the current cycle and total completed chips. In continuous mode the total reads **∞** and the bar shows progress through the current cycle. Toggle **∞** while paused to change modes. The finite count will be at least the current cycle. After 9999 cycles, pause and use **End batch** to stop. End the batch before editing the number.

**Swap chips between cycles**, even for a single file. Automatic mode waits for a fresh power drop and stable return. Manual mode waits for **Chip swapped · Go**. A finite batch stops after its last cycle. You can pause continuous operation and end the batch at any time.

![Two cycles starting at row 05. After the first two chips, swap before returning to row 05.](images/cycles.en.png)

## Automatic retries

ChipFlow retries the same chip up to twice. Ordinary connection failures use delays of about 1 and 2 seconds. Explicit programming or verification failures use delays of about 2 and 3 seconds. ChipFlow checks the probe and waits for stable power. Keep the chip connected during the countdown. Click **Stop retries** or open the log to cancel a pending retry.

**Waiting for core** means the debug port responded but the core was unavailable. Keep the chip connected. ChipFlow waits about five seconds and tries the same speed again. If the probe reports reset low, ChipFlow waits for release and at least 3.5 seconds of stability. If reset stays low for about 12 seconds, check the reset circuit and power supply.

![ChipFlow retains the current speed and queue position during reset recovery.](images/recover.en.png)

![The speed field highlights the next retry clock. The status panel shows the chip and countdown.](images/retry.en.png)

- **Manual speed.** SWD steps down through 4000, 2000, 1000, 500, 200 and 100 kHz. A failed 4000 kHz connection goes to 2000 kHz first, then 1000 kHz. JTAG keeps its speed.
- **Automatic speed.** Ordinary connection failures lower the initial connection speed. Failed readback checks or explicit programming or verification failures lower the transfer speed. Both modes keep the new rate only after success. Cancelling or exhausting retries leaves the previous setting intact.
- **Check the time per chip.** After a retry the log shows each attempt and the total time including retry delays. Time spent swapping chips is excluded.
- The batch stops after both retries fail, or if power changes, the probe disappears, the command times out, protection is reported or the result is uncertain. Check the chip and log before clicking **Retry chip**. Closing the app cancels a pending countdown.
- Only a complete success receipt advances the queue. If all reported banks say `Contents already match`, the log records the skipped write and the chip counts once. Probe cache compatibility warnings stay in the log.

## Detect swaps

**Auto-flash after swap** defaults to on. ChipFlow remembers the setting on this computer. Check the files and models for all remaining rows before starting. Live target voltage appears below the queue while waiting.

1. After the success chime and **Remove chip 01** prompt, check the next model and file. Keep J-Link connected via USB. Follow your fixture procedure to power down the target and remove the chip.

![Live target voltage appears below the queue. The status panel shows the next model and file.](images/waiting.en.png)

2. Wait for **Insert chip 02**, install the next chip and restore target power according to your fixture procedure. Stable power starts the next write. Take as long as you need between chips.

![After a sustained voltage drop, the prompt changes to the next chip.](images/insert.en.png)

> [!WARNING]
> Swap detection uses power changes. The CPUID register used in speed tests identifies the core type and cannot distinguish physical chips. **Cycling power on the same chip can overwrite it with the next file.** Pause before troubleshooting power, adjusting contacts or reinserting a chip. If VTref is fixed, remains high during swaps or power is unreliable, turn off automatic detection. Check each swap before clicking **Chip swapped · Go**.

ChipFlow uses [ShowHWStatus](https://kb.segger.com/J-Link_Commander#ShowHWStatus) on the selected probe to read [VTref](https://kb.segger.com/VTref). It requires at least three samples at or below 0.30 V spanning at least 0.45 seconds. It then requires at least four samples between 1.20 and 5.50 V over at least 0.90 seconds with at most 0.12 V of variation. These are detection thresholds. Follow your hardware specifications for supply settings. The app rechecks the probe and voltage before an automatic write.

## Pause and resume

- Use **Pause auto-flash** while waiting or **Pause after chip** during programming. Opening the log while monitoring also pauses detection.
- Choose **Watch for swap** before removing the old chip. If the next chip is already in place, check the details and choose **Chip swapped · Flash now** below the queue. Subsequent swaps are automatic.
- To change the starting point, pause and choose **… → Flash from here**. This starts the selected chip immediately and resets the count. Earlier rows are marked **Skipped**. For one cycle, starting at chip five of six gives a final count of 2/2.
- Restarting restores progress and waits for input. To reorder the queue, use **End batch** while paused or after a failure. Firmware copies and logs are retained.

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
| Still asked to remove the previous chip | Check VTref below the queue. If the new chip is in place, pause, verify the chip and use **Chip swapped · Flash now**. Use manual mode if VTref never drops. |
| Connection failed | Check target power, VTref, wiring, chip model, interface, probe serial number and speed. Close other debuggers using the probe. |
| Slow cycle | Check each attempt’s clock and duration in the log. If higher rates repeatedly fail to connect, see [SEGGER troubleshooting](https://kb.segger.com/J-Link_Troubleshooting) for interface and signal checks. The speed field shows the interface clock in kHz. |
| Write unconfirmed | Open **Flash log**. Check the Commander exit status and full output, then inspect the chip before retrying. The default timeout is 180 seconds and can be adjusted in Settings. A timeout stops Commander and may leave the chip partially written. |
| Sharing logs | **Open log folder** shows daily logs. Remove serial numbers, filenames, local paths and sensitive firmware details before reporting an issue. |

Programming uses [SEGGER Commander’s LoadFile command](https://kb.segger.com/J-Link_Commander#LoadFile) and its default verification. ChipFlow does not issue a separate full-chip erase. Validate a test board first if bootloader, calibration or other data must be preserved. Tests included real catalog, probe and voltage reads. Real logs were replayed to check write results. Automatic retries and power transitions used a test double. Validate the full sequence on your fixture.

Shortcuts include `Ctrl+I` to add files, `Ctrl+O` for the library, `Ctrl+N` for a new workflow and `Ctrl+L` for the log. With the queue focused, use `Alt+↑/↓` to reorder and `Delete` to remove a row.
