# ChipFlow · J-Link sequential programmer

[简体中文](README.md) · **English**　|　[User guide](docs/guide.en.md) · [Build and test](docs/build.en.md) · [Releases](https://github.com/ahhh11111/ChipFlow-JLink/releases)

Program a sequence of microcontrollers with one J-Link probe. Assign a firmware file and model to each chip. After each successful write, ChipFlow plays a chime and shows the next model and file. It starts the next write when target power drops and returns to a stable level.

**[Download ChipFlow · Windows x64](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64.zip)**　·　[SHA-256 checksums](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/SHA256SUMS.txt)

One executable includes both languages. It opens in Simplified Chinese on first use. Select **EN** in the top-right corner to switch to English instantly. ChipFlow remembers your choice.

![ChipFlow showing an ordered firmware queue, per-chip settings and the first chip to connect.](docs/images/queue.en.png)

## Run your first batch

1. On 64-bit Windows 10 or 11, install the [SEGGER J-Link software package](https://www.segger.com/downloads/jlink/) and make sure .NET Framework 4.8 is available. Extract the ZIP and open **ChipFlow.exe**.
2. Drop firmware files into the queue and arrange them in the order you will swap chips. **One row represents one chip.** To repeat an image, choose **Copy to next chip** in the row menu.
3. Choose **One model** or **Per chip**. Click a model field for SEGGER’s native device selector or use **Quick search** to search the installed catalog. Check the interface, speed and BIN start address.
4. Set **Cycles** in **Flash setup**. Choose a count (default 1) or **∞** for continuous operation. Check the files, models, order and probe, then connect the starting chip.
5. Click **Start flashing** to start at the first chip. To start partway through, select a row and click **Flash from chip N**. **Both actions start immediately without a second prompt.** Wait for the removal prompt, then power down and swap chips following your fixture procedure. Restore power after the insertion prompt.

> [!IMPORTANT]
> **Auto-flash after swap** is on by default. ChipFlow monitors target [VTref](https://kb.segger.com/VTref) and cannot identify the physical chip. **Cycling power on the same chip can overwrite it with the next file.** If VTref is fixed or remains high during swaps, turn this option off and use **Chip swapped · Go** after each swap.

![The queue shows live target voltage and the status panel shows the next chip and file.](docs/images/waiting.en.png)

## Repeat a sequence

Enter 1 to 9999 cycles or select **∞** to keep going until stopped. Select it again to return to a finite count. The workflow retains the setting. Starting at row 5 of 6 with two cycles programs four chips in the order **5 → 6 → 5 → 6**. Swap chips between cycles, even for a single file.

## Pause and resume

Use **Pause auto-flash** while waiting or **Pause after chip** during a write. Choose **Watch for swap** before removing the old chip. If you have already replaced it, check the details and choose **Chip swapped · Flash now** below the queue. To change the starting row, pause and select **… → Flash from here** on the desired row.

## Automatic retries

ChipFlow retries the same chip up to twice on connection failures or explicit programming or verification failures. Keep it connected during the countdown or select **Stop retries**. Power changes, a missing probe, timeouts and uncertain results stop the batch at the current row. A complete success receipt with matching contents counts once.

## Automatic SWD speed

New workflows enable **Auto** beside the speed field for Cortex-M devices on SWD. Click it to enable testing in an older workflow. ChipFlow compares repeated register reads at each speed and uses the highest consecutive passing step. It checks again before every download. A successful receipt saves both connection and transfer speeds for this workflow, model and probe. Select a speed in the field for manual control.

With a manual setting of 4000 kHz, ordinary connection failures trigger retries at **2000 and 1000 kHz**. If the debug port responds but the core is unavailable after a swap, ChipFlow waits for reset recovery and retries at the same speed. Keep power connected during retries and wait for success before swapping chips.

## Reuse your setup

| Task | Behavior |
| --- | --- |
| Run another batch of identical boards | Choose one model. The shared model locks after the first successful write. Start a new batch when the queue finishes. |
| Assemble a product with several different MCUs | Assign models per row and set each BIN address separately. Switching modes preserves individual model selections. |
| Reopen a workflow or transfer it to another PC | Edits update the current workflow in the library. To keep the original, choose **… → Duplicate workflow** first. Export an `.xflow` package, then import it on the other PC. |
| Recover after retries stop or a write is interrupted | Inspect the chip and log before clicking **Retry chip**. A restart restores progress and waits for input. |

Supported formats include HEX, BIN, ELF and S-Record over SWD or JTAG. The suggested BIN address comes from the first flash region in the installed catalog. Check your actual link address, especially with bootloaders or partitions.

## Validation

The installed device catalog, native picker, USB probe enumeration, target voltage and both languages were tested on Windows. Replays of real Commander output covered connection failure, successful programming and matching contents. Automatic retries and swaps used a test double. Verify the full sequence on your fixture before production.

[Troubleshooting and logs](docs/guide.en.md#troubleshooting) · [Report an issue](https://github.com/ahhh11111/ChipFlow-JLink/issues/new/choose)

ChipFlow is an independent tool. The SEGGER driver, DLLs and device database come from your local J-Link installation and are excluded from this repository and its releases.
