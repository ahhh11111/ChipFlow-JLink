# ChipFlow · J-Link sequential programmer

[简体中文](README.md) · **English**　|　[User guide](docs/guide.en.md) · [Build and test](docs/build.en.md) · [Releases](https://github.com/ahhh11111/ChipFlow-JLink/releases)

Program a sequence of microcontrollers with one J-Link probe. Assign a firmware file and model to each chip. After a successful write, ChipFlow plays a chime, shows the next model and filename, and waits for you to swap the chip.

**[Download in English · Windows x64](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64-en.zip)**　·　[中文默认版](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/ChipFlow-win-x64-zh-CN.zip)　·　[SHA-256 checksums](https://github.com/ahhh11111/ChipFlow-JLink/releases/latest/download/SHA256SUMS.txt)

![ChipFlow showing an ordered firmware queue, per-chip settings and the first chip to connect.](docs/images/queue.en.png)

## Run your first batch

1. On 64-bit Windows 10 or 11, install the [SEGGER J-Link software package](https://www.segger.com/downloads/jlink/) and make sure .NET Framework 4.8 is available. Extract the English ZIP and open **ChipFlow.exe**.
2. Drop firmware files into the queue and arrange them in the order you will swap chips. **One row represents one chip.** To repeat an image, choose **Copy to next chip** in the row menu.
3. Choose **One model** or **Per chip**. Click a model field for SEGGER’s native device selector or use **Quick search** to search the installed catalog. Check the interface, speed and BIN start address.
4. Click **Save workflow**. Enable **Dry run** in the lower-right corner to rehearse the sequence. This checks settings and file copies without writing to a target.
5. Turn off Dry run, connect the first chip, click **Start flashing** and confirm. After each successful write, swap chips according to your fixture procedures, then click **Chip swapped · Go**.

> [!IMPORTANT]
> The operator confirms each swap. ChipFlow cannot tell whether the physical chip has changed. Continuing starts the next write immediately. If a write fails, keep the current chip in place and check the log.

## Reuse your setup

| Task | Behavior |
| --- | --- |
| Run another batch of identical boards | Choose one model. The shared model locks after the first successful write. Start a new batch when the queue finishes. |
| Assemble a product with several different MCUs | Assign models per row and set each BIN address separately. Switching modes preserves individual model selections. |
| Reopen a workflow or transfer it to another PC | The library stores firmware copies and settings. Export an `.xflow` package, then import and save it on the other PC. |
| Recover from a failed or interrupted write | ChipFlow preserves the current row and completed count. Inspect the chip before retrying. Restarting never triggers a write. |

Supported formats include HEX, BIN, ELF and S-Record over SWD or JTAG. The suggested BIN address comes from the first flash region in the installed catalog. Check your actual link address, especially with bootloaders or partitions.

## Validation

The installed device catalog, native picker, USB probe enumeration and both desktop languages were tested on Windows. The write path was exercised with a simulated Commander process. **Flashing a physical target board has not yet been verified.** Validate one board with known firmware before using a production batch.

[Troubleshooting and logs](docs/guide.en.md#troubleshooting) · [Report an issue](https://github.com/ahhh11111/ChipFlow-JLink/issues/new/choose)

ChipFlow is an independent tool. The SEGGER driver, DLLs and device database come from your local J-Link installation and are excluded from this repository and its releases.
