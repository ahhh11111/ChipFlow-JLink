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
4. Set **Cycles** in **Flash settings**. The default is 1. Check the models, files and order. To start partway through, select a row and click **Start at chip N** below the queue.
5. Connect the starting chip and click **Start flashing**, or use the dialog already open for a custom start. Confirm the write. Wait for the removal prompt, then power down and swap chips following your fixture procedure. Restore power after the insertion prompt.

> [!IMPORTANT]
> **Auto-flash after swap** is on by default. ChipFlow monitors target [VTref](https://kb.segger.com/VTref) and cannot identify the physical chip. **Cycling power on the same chip can overwrite it with the next file.** If VTref is fixed or remains high during swaps, turn this option off and use **Chip swapped · Go** after each swap.

![The queue shows live target voltage and the status panel shows the next chip and file.](docs/images/waiting.en.png)

## Repeat a sequence

Enter 1 to 9999 cycles or click **− / +**. The workflow retains the count. Each cycle runs from the chosen starting row through the end of the queue. For example, starting at row 5 of 6 with two cycles programs four chips in the order **5 → 6 → 5 → 6**. A fresh swap is required between cycles. Programming stops after the last cycle.

## Pause and resume

Use **Pause auto-flash** while waiting or **Pause after chip** during a write. Choose **Resume auto-flash**, then **Watch for swap** if the old chip is still in place. If you have already replaced it and checked the details, choose **Flash now**. To change the starting row, pause and select **… → Start here** on the desired row. Progress counts only successful writes within the new range.

## Reuse your setup

| Task | Behavior |
| --- | --- |
| Run another batch of identical boards | Choose one model. The shared model locks after the first successful write. Start a new batch when the queue finishes. |
| Assemble a product with several different MCUs | Assign models per row and set each BIN address separately. Switching modes preserves individual model selections. |
| Reopen a workflow or transfer it to another PC | Edits update the current workflow in the library. To keep the original, choose **… → Duplicate workflow** first. Export an `.xflow` package, then import it on the other PC. |
| Recover from a failed or interrupted write | ChipFlow preserves the current row and completed count. Inspect the chip before retrying. Restarting never triggers a write. |

Supported formats include HEX, BIN, ELF and S-Record over SWD or JTAG. The suggested BIN address comes from the first flash region in the installed catalog. Check your actual link address, especially with bootloaders or partitions.

## Validation

The installed device catalog, native picker, USB probe enumeration, live target voltage readings and both desktop languages were tested on Windows. Power transitions and writes were tested with a simulated Commander process. **The complete physical swap and write sequence remains unverified.** Validate one board with known firmware before using a production batch.

[Troubleshooting and logs](docs/guide.en.md#troubleshooting) · [Report an issue](https://github.com/ahhh11111/ChipFlow-JLink/issues/new/choose)

ChipFlow is an independent tool. The SEGGER driver, DLLs and device database come from your local J-Link installation and are excluded from this repository and its releases.
