using System;
using System.Collections.Generic;

namespace ChipFlow {
    // Both languages are present in the same executable. Change only between operations.
    internal static class L {
        public const string ProgramDescription = "芯序 ChipFlow · J-Link";
        public const string Product = "芯序 ChipFlow";
        public static bool English {get; private set;}
        public static string Language {get{return English ? "en" : "zh-CN";}}
        public static string ChipCount(int count){
            return count + (English ? (count == 1 ? " chip" : " chips") : " 片");
        }

        static readonly Dictionary<string,string> messages=new Dictionary<string,string>(StringComparer.Ordinal);
        static L(){ Select("zh-CN"); }

        // Only translate known application messages, never user input or raw Commander output.
        public static string TranslateMessage(string source){
            string value;
            return source!=null && messages.TryGetValue(source,out value) ? value : source;
        }
        static string Text(string zh,string en){
            string chosen=English?en:zh;
            messages[zh]=messages[en]=chosen;
            return chosen;
        }


        // Swap detection and batch position
        public static string Cycles {get; private set;}
        public static string CycleHint {get; private set;}
        public static string Unlimited {get; private set;}
        public static string InfiniteLabel {get; private set;}
        public static string LimitCycles {get; private set;}
        public static string UnlimitedProgress {get; private set;}
        public static string AlreadyMatches {get; private set;}
        public static string RetryEta {get; private set;}
        public static string ClockFound {get; private set;}
        public static string NoClock {get; private set;}
        public static string CoreNotReady {get; private set;}
        public static string BadClock {get; private set;}
        public static string ResetHeld {get; private set;}
        public static string WaitReset {get; private set;}
        public static string Recovering {get; private set;}
        public static string AutoRate {get; private set;}
        public static string RateTip {get; private set;}
        public static string RatePending {get; private set;}
        public static string RateTesting {get; private set;}
        public static string TestingTitle {get; private set;}
        public static string AttachFallback {get; private set;}
        public static string RateConfirmed {get; private set;}
        public static string AutoClockHint {get; private set;}
        public static string SpeedFail {get; private set;}
        public static string RescanRetry {get; private set;}
        public static string RetryCount {get; private set;}
        public static string ReducedSpeed {get; private set;}
        public static string SpeedRetained {get; private set;}
        public static string TotalChipTime {get; private set;}
        public static string RetryLink {get; private set;}
        public static string RetryWrite {get; private set;}
        public static string CancelRetry {get; private set;}
        public static string RetryStopped {get; private set;}
        public static string RetryLimit {get; private set;}
        public static string RetryPending {get; private set;}
        public static string RetryGuard {get; private set;}
        public static string ResumeTip {get; private set;}
        public static string DirectHint {get; private set;}
        public static string FewerCycles {get; private set;}
        public static string MoreCycles {get; private set;}
        public static string CycleDisplay {get; private set;}
        public static string CyclesFinished {get; private set;}
        public static string RepeatInfo {get; private set;}
        public static string AutoSwap {get; private set;}
        public static string AutoHint {get; private set;}
        public static string StartHere {get; private set;}
        public static string StartSelected {get; private set;}
        public static string Skipped {get; private set;}
        public static string PartialComplete {get; private set;}
        public static string PartialCount {get; private set;}
        public static string PauseWatch {get; private set;}
        public static string PauseAfter {get; private set;}
        public static string WillPause {get; private set;}
        public static string Paused {get; private set;}
        public static string Pausing {get; private set;}
        public static string ResumeWatch {get; private set;}
        public static string FlashSwapped {get; private set;}
        public static string WaitOff {get; private set;}
        public static string NextFile {get; private set;}
        public static string Settling {get; private set;}
        public static string MonitorOn {get; private set;}
        public static string MonitorOff {get; private set;}
        public static string AwaitRemoval {get; private set;}
        public static string AwaitInsert {get; private set;}
        public static string StableCheck {get; private set;}
        public static string VoltageUnavailable {get; private set;}
        public static string VoltageChanged {get; private set;}
        public static string SamplingGap {get; private set;}
        public static string MonitorFault {get; private set;}
        public static string AutoReady {get; private set;}
        public static string DetachedLog {get; private set;}

        // Session and batch status
        public static string LogWriteFailure {get; private set;}
        public static string SessionNotSaved {get; private set;}
        public static string PreferencesNotSaved {get; private set;}
        public static string DefaultWorkflow {get; private set;}
        public static string NewWorkflow {get; private set;}
        public static string SwitchTooltip {get; private set;}
        public static string MuteHint {get; private set;}
        public static string UnmuteHint {get; private set;}
        public static string DeviceTotal {get; private set;}
        public static string ProbeCountLabel {get; private set;}
        public static string NoUsbProbe {get; private set;}
        public static string ScanError {get; private set;}
        public static string Scanning {get; private set;}
        public static string NoCommander {get; private set;}
        public static string ChooseProbe {get; private set;}
        public static string ProbeOffline {get; private set;}
        public static string ProbeSettingsHint {get; private set;}
        public static string ScanHint {get; private set;}
        public static string SingleModel {get; private set;}
        public static string IndividualModels {get; private set;}
        public static string ChipPrefix {get; private set;}
        public static string ModelSuffix {get; private set;}
        public static string ChipModel {get; private set;}
        public static string AddFilesFirst {get; private set;}
        public static string SelectDevice {get; private set;}
        public static string NativePickerHint {get; private set;}
        public static string PickAgain {get; private set;}
        public static string BinAddress {get; private set;}
        public static string Address {get; private set;}
        public static string BinOnlyNotice {get; private set;}
        public static string AddressFromFile {get; private set;}
        public static string AddressAutomatic {get; private set;}
        public static string AddressManual {get; private set;}
        public static string BinAddressHint {get; private set;}
        public static string ChooseSpeed {get; private set;}
        public static string UnknownNativeDevice {get; private set;}
        public static string NativePickerUnavailable {get; private set;}
        public static string MissingModel {get; private set;}
        public static string AwaitingFirmware {get; private set;}
        public static string OneFilePerChip {get; private set;}
        public static string SwapOnChime {get; private set;}
        public static string SwapOnSuccess {get; private set;}
        public static string StartFlash {get; private set;}
        public static string Importing {get; private set;}
        public static string CopyingFiles {get; private set;}
        public static string BatchComplete {get; private set;}
        public static string BatchFinished {get; private set;}
        public static string RemoveLastChip {get; private set;}
        public static string AnotherBatch {get; private set;}
        public static string ChipNumber {get; private set;}
        public static string Flashing {get; private set;}
        public static string KeepConnected {get; private set;}
        public static string Busy {get; private set;}
        public static string InsertNext {get; private set;}
        public static string ConfirmSwap {get; private set;}
        public static string CheckSettings {get; private set;}
        public static string WriteUnconfirmed {get; private set;}
        public static string RetryChip {get; private set;}
        public static string ChooseChipModel {get; private set;}
        public static string InspectConfig {get; private set;}
        public static string PickModel {get; private set;}
        public static string InsertFirst {get; private set;}
        public static string LoadingCatalog {get; private set;}
        public static string ReadingDevices {get; private set;}
        public static string NoUsableProbe {get; private set;}
        public static string SelectSerial {get; private set;}
        public static string CheckUsb {get; private set;}
        public static string RetryPower {get; private set;}
        public static string ProbeChanged {get; private set;}
        public static string CannotCheckpoint {get; private set;}
        public static string Flash {get; private set;}
        public static string StartedChip {get; private set;}
        public static string ChipSeparator {get; private set;}
        public static string SaveProgressFailed {get; private set;}
        public static string ProgressErrorTitle {get; private set;}
        public static string ProgressErrorDetail {get; private set;}
        public static string EndBatchTitle {get; private set;}
        public static string CompletedSoFar {get; private set;}
        public static string ResetWarning {get; private set;}
        public static string EndBatch {get; private set;}
        public static string BatchEnded {get; private set;}

        // Storage
        public static string InvalidPlan {get; private set;}
        public static string InvalidEntry {get; private set;}
        public static string InvalidSession {get; private set;}
        public static string InterruptedWrite {get; private set;}
        public static string NoJob {get; private set;}
        public static string NoRunningJob {get; private set;}
        public static string CannotReset {get; private set;}
        public static string BadId {get; private set;}
        public static string BadDigest {get; private set;}
        public static string FileSizeError {get; private set;}
        public static string ChangedLength {get; private set;}
        public static string WrongLength {get; private set;}
        public static string PackageHashError {get; private set;}
        public static string UnsupportedFile {get; private set;}
        public static string SupportedFormats {get; private set;}
        public static string MissingFile {get; private set;}
        public static string OversizePackage {get; private set;}
        public static string NoManifest {get; private set;}
        public static string BadPackage {get; private set;}

        // Native device selector
        public static string NoPicker {get; private set;}
        public static string MissingCommander {get; private set;}
        public static string MissingDll {get; private set;}
        public static string MissingDeviceName {get; private set;}
        public static string BadDeviceName {get; private set;}

        // Dialogs
        public static string CloseDialog {get; private set;}
        public static string Cancel {get; private set;}
        public static string GotIt {get; private set;}
        public static string LinkSpeed {get; private set;}
        public static string UsbProbe {get; private set;}
        public static string Confirm {get; private set;}
        public static string MissingCatalog {get; private set;}
        public static string SpecifyCommander {get; private set;}
        public static string SearchHint {get; private set;}
        public static string NoDevices {get; private set;}
        public static string RecentFirst {get; private set;}
        public static string DevicesAndAliases {get; private set;}
        public static string ResultLimit {get; private set;}
        public static string MatchCount {get; private set;}
        public static string DeviceSearch {get; private set;}
        public static string NativeDialog {get; private set;}
        public static string UseModel {get; private set;}
        public static string Browse {get; private set;}
        public static string BrowseCommander {get; private set;}
        public static string AutoProbe {get; private set;}
        public static string Disconnected {get; private set;}
        public static string DeviceTimeout {get; private set;}
        public static string ChipDone {get; private set;}
        public static string BatchDone {get; private set;}
        public static string Failed {get; private set;}
        public static string FindAutomatically {get; private set;}
        public static string TestSound {get; private set;}
        public static string Settings {get; private set;}
        public static string SaveSettings {get; private set;}
        public static string InvalidCommander {get; private set;}
        public static string InvalidTimeout {get; private set;}
        public static string LogCaption {get; private set;}
        public static string CopyLog {get; private set;}
        public static string Copied {get; private set;}
        public static string ClipboardBusy {get; private set;}
        public static string FlashLog {get; private set;}
        public static string OpenLogFolder {get; private set;}
        public static string Close {get; private set;}

        // Commander
        public static string AddFirmwareHint {get; private set;}
        public static string ChooseModelHint {get; private set;}
        public static string MissingModelInDb {get; private set;}
        public static string EnterHexAddress {get; private set;}
        public static string OutsideFlash {get; private set;}
        public static string AddressOverflow {get; private set;}
        public static string LaunchFailed {get; private set;}
        public static string LocateCommander {get; private set;}
        public static string ScanFailed {get; private set;}
        public static string CatalogFailed {get; private set;}
        public static string UnsupportedFormat {get; private set;}
        public static string InvalidBinAddress {get; private set;}
        public static string InvalidArguments {get; private set;}
        public static string Timeout {get; private set;}
        public static string LowVoltage {get; private set;}
        public static string LinkFailed {get; private set;}
        public static string VerifyFailed {get; private set;}
        public static string CommanderError {get; private set;}
        public static string NoSuccessReceipt {get; private set;}
        public static string WriteSuccess {get; private set;}
        public static string CheckPath {get; private set;}
        public static string SelectProbeHint {get; private set;}
        public static string MissingPinnedProbe {get; private set;}
        public static string ChangedDigest {get; private set;}

        // Workflow library
        public static string WorkflowCreated {get; private set;}
        public static string WorkflowOpened {get; private set;}
        public static string SavePlanFailed {get; private set;}
        public static string CopySuffix {get; private set;}
        public static string WorkflowName {get; private set;}
        public static string NameLength {get; private set;}
        public static string DuplicateName {get; private set;}
        public static string CopyWorkflow {get; private set;}
        public static string Rename {get; private set;}
        public static string Import {get; private set;}
        public static string Export {get; private set;}
        public static string ExportWithFiles {get; private set;}
        public static string PackageFilter {get; private set;}
        public static string Exported {get; private set;}
        public static string ExportFailed {get; private set;}
        public static string OpenPackage {get; private set;}
        public static string ImportFailed {get; private set;}
        public static string WorkflowQuery {get; private set;}
        public static string WorkflowCount {get; private set;}
        public static string UnreadableCount {get; private set;}
        public static string LibraryEmpty {get; private set;}
        public static string LibraryEmptyHint {get; private set;}
        public static string OpenFailed {get; private set;}
        public static string Open {get; private set;}
        public static string Delete {get; private set;}
        public static string DeleteWorkflow {get; private set;}
        public static string DeletePrompt {get; private set;}
        public static string ConfirmDelete {get; private set;}
        public static string Removed {get; private set;}
        public static string DeleteFailed {get; private set;}
        public static string NoWorkflows {get; private set;}
        public static string TryAnotherQuery {get; private set;}
        public static string Library {get; private set;}

        // Main window
        public static string AlreadyRunning {get; private set;}
        public static string AppName {get; private set;}
        public static string Fault {get; private set;}
        public static string OperationFailed {get; private set;}
        public static string StartupFailed {get; private set;}
        public static string DefaultSettings {get; private set;}
        public static string SessionWarning {get; private set;}
        public static string WindowTitle {get; private set;}
        public static string WaitToClose {get; private set;}
        public static string QuitUnsaved {get; private set;}
        public static string WorkspaceNote {get; private set;}
        public static string Subtitle {get; private set;}
        public static string ScanUsb {get; private set;}
        public static string Sound {get; private set;}
        public static string Minimize {get; private set;}
        public static string Maximize {get; private set;}
        public static string SwitchFlow {get; private set;}
        public static string LibraryHint {get; private set;}
        public static string New {get; private set;}
        public static string NewHint {get; private set;}
        public static string WorkflowActions {get; private set;}
        public static string FlashSettings {get; private set;}
        public static string SharedHint {get; private set;}
        public static string SeparateHint {get; private set;}
        public static string QuickSearch {get; private set;}
        public static string RecentHint {get; private set;}
        public static string ChooseModel {get; private set;}
        public static string Interface {get; private set;}
        public static string Speed {get; private set;}
        public static string BinOnly {get; private set;}
        public static string ResetAddress {get; private set;}
        public static string RunAfter {get; private set;}
        public static string RunHint {get; private set;}
        public static string Done {get; private set;}
        public static string EndHint {get; private set;}
        public static string LogHint {get; private set;}

        // Queue
        public static string FileFilter {get; private set;}
        public static string Queue {get; private set;}
        public static string ClearQueue {get; private set;}
        public static string AddFiles {get; private set;}
        public static string AddHint {get; private set;}
        public static string DropFiles {get; private set;}
        public static string Formats {get; private set;}
        public static string RowNumber {get; private set;}
        public static string FileName {get; private set;}
        public static string Status {get; private set;}
        public static string DragHint {get; private set;}
        public static string UpHint {get; private set;}
        public static string DownHint {get; private set;}
        public static string RemoveHint {get; private set;}
        public static string Replace {get; private set;}
        public static string QueueFull {get; private set;}
        public static string QueueLimit {get; private set;}
        public static string Replaced {get; private set;}
        public static string Added {get; private set;}
        public static string AddedHint {get; private set;}
        public static string AddFailed {get; private set;}
        public static string ConfirmClear {get; private set;}
        public static string ClearPrompt {get; private set;}
        public static string ClearDetail {get; private set;}
        public static string ClearAll {get; private set;}
        public static string Up {get; private set;}
        public static string Down {get; private set;}
        public static string Duplicate {get; private set;}
        public static string Remove {get; private set;}
        public static string OrderLocked {get; private set;}
        public static string OrderHint {get; private set;}
        public static string NeedsAddress {get; private set;}
        public static string Writing {get; private set;}
        public static string Swap {get; private set;}
        public static string NeedsSetup {get; private set;}
        public static string Check {get; private set;}
        public static string Ready {get; private set;}
        public static string FileActions {get; private set;}

        // Accessibility
        public static string On {get; private set;}
        public static string Off {get; private set;}

        public static void Select(string language){
            English=String.Equals(language,"en",StringComparison.OrdinalIgnoreCase);
            messages.Clear();

            // Swap detection and batch position
            Cycles=Text("循环次数", "Cycles");
            CycleHint=Text("输入 1 到 9999 轮，或点 ∞ 无限循环。每次烧录成功后均需换片。", "Enter 1–9999 cycles or select ∞ to repeat until stopped. Swap chips after each success.");
            Unlimited=Text("无限循环", "Repeat forever");
            InfiniteLabel=Text("无限", "Unlimited");
            LimitCycles=Text("关闭无限循环，恢复有限次数", "Return to a finite number of cycles");
            UnlimitedProgress=Text("第 {0} 轮 · 无限循环", "Cycle {0} · Continuous");
            AlreadyMatches=Text("内容已一致，跳过写入", "Contents already match. Write skipped.");
            RetryEta=Text("{0} 秒后重试 · 第 {1:00} 片", "Retry in {0}s · Chip {1:00}");
            ReducedSpeed=Text("SWD 从 {0} 降至 {1} kHz。重试成功后，本流程会沿用这个速度。", "SWD reduced from {0} to {1} kHz. A successful retry keeps this speed for the workflow.");
            SpeedRetained=Text("SWD 已从 {0} 降至 {1} kHz，后续沿用此速度。", "SWD reduced from {0} to {1} kHz. This workflow will keep the new speed.");
            TotalChipTime=Text("本片总耗时 {0:0.0} 秒，含重试等待。", "Total for this chip including retry delays · {0:0.0} s");
            ClockFound=Text("测速通过 {0} kHz，写入前将再次检查。", "Speed test passed at {0} kHz. Rechecking before programming.");
            NoClock=Text("未找到可验证的 SWD 速度，未写入。请检查连接或手动选速。", "No SWD speed verified. Check the connection or choose a manual speed.");
            CoreNotReady=Text("已识别调试口，内核尚未响应。请检查复位线和供电。", "Debug port found. Core unavailable. Check reset and power.");
            BadClock=Text("读回数据不一致，未开始下载。", "Readback mismatch. Download did not start.");
            ResetHeld=Text("复位线仍为低电平，未开始写入。请检查 RESET 和供电。", "Reset still low. No write started. Check RESET and power.");
            WaitReset=Text("等待复位释放", "Waiting for reset");
            Recovering=Text("等待内核恢复", "Waiting for core");
            AutoRate=Text("自动", "Auto");
            RateTip=Text("自动测速适用于 Cortex-M 的 SWD 接口。切回自动可重新测速。成功后按流程、型号和探针保留速度。", "Test SWD on Cortex-M. Enable again to retest. The successful speed is saved per workflow, model and probe.");
            RatePending=Text("待测速", "Test on start");
            RateTesting=Text("正在测速", "Testing");
            TestingTitle=Text("正在测试 SWD 速度", "Testing SWD speed");
            AttachFallback=Text("改用 {0} kHz 建立连接，下载速度单独验证。", "Connecting at {0} kHz. Download speed is checked separately.");
            RateConfirmed=Text("当前型号后续沿用 {0} kHz。", "Using {0} kHz for this model on subsequent chips.");
            AutoClockHint=Text("已验证的 SWD 速度 · {0} kHz。点击可手动改速。", "Verified SWD speed · {0} kHz. Click to select a manual speed.");
            SpeedFail=Text("速度校验未通过", "Speed check failed");
            RescanRetry=Text("重试测速 {0}/{1}", "Retry speed test {0}/{1}");
            RetryCount=Text("自动重试 {0}/{1} · {2} kHz", "Auto-retry {0}/{1} · {2} kHz");
            RetryLink=Text("连接失败", "Connection failed");
            RetryWrite=Text("写入未通过校验", "Write failed");
            CancelRetry=Text("停止重试", "Stop retries");
            RetryStopped=Text("已停止重试，停留在当前片。", "Retries stopped. Current chip retained.");
            RetryLimit=Text("已达到自动重试上限，停留在当前片。", "Retry limit reached. Stopped on this chip.");
            RetryPending=Text("待重试", "Retry");
            RetryGuard=Text("请勿换片，正在检查供电和探针。", "Keep this chip connected. Checking power and probe.");
            ResumeTip=Text("先开始检测，再断电换片。如果已经换好，请点队列下方的“已换片，立即烧录”。", "Start watching before removing the old chip. If already swapped, use the button below the queue.");
            DirectHint=Text("点击后立即写入当前芯片。请先核对型号、固件和接线。", "Click to flash immediately. Check the model, firmware and wiring first.");
            FewerCycles=Text("减少一轮", "One fewer cycle");
            MoreCycles=Text("增加一轮", "One more cycle");
            CycleDisplay=Text("第 {0} / {1} 轮", "Cycle {0} / {1}");
            CyclesFinished=Text("共完成 {0} 轮，已烧录 {1} 片。可取下最后一片。", "Completed {0} cycles and flashed {1} chips. Remove the last chip.");
            RepeatInfo=Text(" × {0} 轮", " × {0} cycles");
            AutoSwap=Text("换片后自动烧录", "Auto-flash after swap");
            AutoHint=Text("VTref 稳定断电、再上电后自动烧录下一片。同一片重新上电也会触发。", "A stable VTref drop and return starts the next write, even if the same chip is powered back on.");
            StartHere=Text("从这片开始烧录", "Flash from here");
            StartSelected=Text("从第 {0:00} 片开始烧录", "Flash from chip {0:00}");
            Skipped=Text("已跳过", "Skipped");
            PartialComplete=Text("本批烧录完成", "Batch complete");
            PartialCount=Text("已烧录 {0} 片   ·   跳过前 {1} 片", "Flashed {0}   ·   Skipped {1}");
            PauseWatch=Text("暂停自动烧录", "Pause auto-flash");
            PauseAfter=Text("本片后暂停", "Pause after chip");
            WillPause=Text("本片后将暂停", "Pause queued");
            Paused=Text("已暂停 · ", "Paused · ");
            Pausing=Text("正在暂停…", "Pausing…");
            ResumeWatch=Text("继续检测换片", "Watch for swap");
            FlashSwapped=Text("已换片，立即烧录", "Chip swapped · Flash now");
            WaitOff=Text("请取下第 {0:00} 片", "Remove chip {0:00}");
            NextFile=Text("下一片   ·   ", "Next   ·   ");
            Settling=Text("正在确认第 {0:00} 片供电", "Checking power · Chip {0:00}");
            MonitorOn=Text("自动烧录已开启，等待目标板断电。", "Auto-flash active. Waiting for target power to drop.");
            MonitorOff=Text("自动烧录已暂停，当前进度保留。", "Auto-flash paused. Progress retained.");
            AwaitRemoval=Text("等待目标板断电", "Waiting for power off");
            AwaitInsert=Text("已断开，等待下一片上电", "Target off · Waiting for power");
            StableCheck=Text("供电稳定后自动烧录", "Checking stable power");
            VoltageUnavailable=Text("无法读取目标板 VTref。请检查 J-Link 和目标板接线。", "Cannot read target VTref. Check the probe and target wiring.");
            VoltageChanged=Text("目标电压不足或已变化，未开始写入。请检查目标板和 VTref。", "Power is low or changed. No write started. Check the board and VTref.");
            SamplingGap=Text("检测中断，换片状态未知。请核实当前芯片后继续。", "Sampling interrupted. Check which chip is in place before resuming.");
            MonitorFault=Text("换片检测已暂停", "Swap detection paused");
            AutoReady=Text("已检测到稳定供电，准备烧录第 {0:00} 片。", "Target power stable. Preparing chip {0:00}.");
            DetachedLog=Text("已检测到目标板断电。", "Target power off detected.");

            // Session and batch status
            LogWriteFailure=Text("日志无法写入磁盘 · ", "Could not write the log · ");
            SessionNotSaved=Text("工作区未保存 · ", "Workspace not saved · ");
            PreferencesNotSaved=Text("设置未保存 · ", "Settings not saved · ");
            DefaultWorkflow=Text("新流程", "New workflow");
            NewWorkflow=Text("未命名流程", "Untitled workflow");
            SwitchTooltip=Text("  ·  切换流程", "  ·  Switch workflow");
            MuteHint=Text("提示音已开启 · 点击静音", "Sound on · Click to mute");
            UnmuteHint=Text("提示音已关闭 · 点击开启", "Muted · Click to enable sound");
            DeviceTotal=Text(" 个型号及别名   ·   ", " devices and aliases   ·   ");
            ProbeCountLabel=Text("发现 {0} 个 USB 探针", "USB probes found · {0}");
            NoUsbProbe=Text("未检测到 USB 探针", "No USB probes found");
            ScanError=Text("读取 J-Link 失败 · ", "Could not read J-Link information · ");
            Scanning=Text("正在检测探针", "Scanning for probes");
            NoCommander=Text("未找到 Commander", "Commander not found");
            ChooseProbe=Text("请选择探针", "Choose a probe");
            ProbeOffline=Text("探针未连接", "Probe offline");
            ProbeSettingsHint=Text("打开设置选择探针", "Select a probe in Settings");
            ScanHint=Text("  ·  点击重新检测", "  ·  Click to rescan");
            SingleModel=Text("统一型号", "One model");
            IndividualModels=Text("逐片设置", "Per chip");
            ChipPrefix=Text("第 ", "Chip ");
            ModelSuffix=Text(" 片型号", " model");
            ChipModel=Text("单片机型号", "Chip model");
            AddFilesFirst=Text("添加固件后逐片选择", "Add files to choose models");
            SelectDevice=Text("选择 J-Link 设备型号", "Choose a J-Link device");
            NativePickerHint=Text("打开 SEGGER 原厂设备选择窗口", "Open SEGGER's device selector");
            PickAgain=Text("   ·   点击重新选择", "   ·   Click to change");
            BinAddress=Text("BIN 起始地址", "BIN start address");
            Address=Text("起始地址", "Start address");
            BinOnlyNotice=Text("仅 BIN 文件需要设置", "Required only for BIN files");
            AddressFromFile=Text("使用固件内的地址", "Set by the firmware file");
            AddressAutomatic=Text("随型号自动填入", "Device default");
            AddressManual=Text("手动设置", "Custom");
            BinAddressHint=Text("BIN 使用十六进制起始地址。清空或点击还原按钮可恢复型号默认值。", "Enter the hexadecimal BIN start address. Clear the field or click Reset to restore the device default.");
            ChooseSpeed=Text("选择接口速度", "Select interface speed");
            UnknownNativeDevice=Text("原厂所选型号不在当前 Commander 设备库中，请重新选择。", "The selected device is missing from the Commander catalog. Choose another model.");
            NativePickerUnavailable=Text("原厂选型窗口不可用 · ", "SEGGER device selector unavailable · ");
            MissingModel=Text("未选型号", "No model");
            AwaitingFirmware=Text("等待添加固件", "Add firmware to begin");
            OneFilePerChip=Text("每个固件对应一片单片机，", "One file per chip. ");
            SwapOnChime=Text("听到提示音后手动换片。", "Swap chips after the chime.");
            SwapOnSuccess=Text("烧录完成后手动换片。", "Swap chips after each successful write.");
            StartFlash=Text("开始烧录", "Start flashing");
            Importing=Text("正在导入固件", "Loading files");
            CopyingFiles=Text("正在复制固件并计算文件指纹…", "Copying firmware and checking file fingerprints…");
            BatchComplete=Text("全部烧录完成", "Batch complete");
            BatchFinished=Text("本批 ", "Chips completed · ");
            RemoveLastChip=Text(" 片均已完成，可以取下最后一片。", ". You can remove the last chip.");
            AnotherBatch=Text("再来一批", "New batch");
            ChipNumber=Text("第 {0:00} 片", "Chip {0:00}");
            Flashing=Text("正在烧录", "Flashing");
            KeepConnected=Text("请勿拔插   ·   ", "Keep connected   ·   ");
            Busy=Text("   处理中", "   Working");
            InsertNext=Text("请换上", "Insert ");
            ConfirmSwap=Text("已换片，继续", "Chip swapped · Go");
            CheckSettings=Text("检查配置", "Check setup");
            WriteUnconfirmed=Text("写入未确认", "Write unconfirmed");
            RetryChip=Text("重试当前片", "Retry chip");
            ChooseChipModel=Text("请选择单片机型号", "Select a chip model");
            InspectConfig=Text("请检查烧录配置", "Check flash settings");
            PickModel=Text("选择型号", "Select model");
            InsertFirst=Text("请接入第 01 片", "Connect Chip 01");
            LoadingCatalog=Text("正在读取型号库", "Loading device catalog");
            ReadingDevices=Text("正在加载本机 J-Link 的设备信息…", "Reading devices from your J-Link installation…");
            NoUsableProbe=Text("未找到可用探针", "No available probe");
            SelectSerial=Text("检测到多个 USB 探针。请在设置中选择要使用的序列号。", "Multiple USB probes detected. Pick a serial number in Settings.");
            CheckUsb=Text("请检查探针连接及设置中的序列号，连接后点击顶部探针名称重新检测。", "Check the USB connection and the serial number in Settings. Click the probe name in the header to scan again.");
            RetryPower=Text("目标电压不足或已变化，已停止重试。请核对当前芯片和供电。", "Power changed. Retries stopped. Check the chip and supply.");
            ProbeChanged=Text("探针信息变化，请重新检测。", "Probe selection changed. Scan again.");
            CannotCheckpoint=Text("无法保存进度，未开始写入。请检查磁盘权限。", "Unable to save progress. The write did not start. Check folder permissions.");
            Flash=Text("烧录", "Flash");
            StartedChip=Text("开始 · 第 ", " started · Chip ");
            ChipSeparator=Text(" 片 · ", " · ");
            SaveProgressFailed=Text("本批进度无法保存，重新打开前请手动记录最后完成的片数。", "Progress could not be saved. Record the last completed chip before reopening the app.");
            ProgressErrorTitle=Text("进度保存失败", "Could not save progress");
            ProgressErrorDetail=Text("当前结果已显示在界面中，关闭前请记录完成片数。", "The latest result is on screen. Record the number completed before closing.");
            EndBatchTitle=Text("结束本批？", "End this batch?");
            CompletedSoFar=Text("本批已完成 ", "Completed · ");
            ResetWarning=Text(" 片。结束后会清零进度，固件和日志保留。", ". Ending the batch resets progress and keeps the firmware and logs.");
            EndBatch=Text("结束本批", "End batch");
            BatchEnded=Text("已结束本批，重新开始将从第一片执行。", "Batch ended. The next batch starts with the first chip.");

            // Storage
            InvalidPlan=Text("流程格式或参数无效，请检查流程文件。", "Invalid workflow format or settings. Check the workflow file.");
            InvalidEntry=Text("流程中含有无效的固件条目。", "The workflow contains an invalid firmware entry.");
            InvalidSession=Text("上次进度不完整，请从流程库重新打开。", "Saved progress is incomplete. Reopen the workflow from the library.");
            InterruptedWrite=Text("上次写入中断，结果未知。请核实当前芯片后再决定是否重试。", "The previous write was interrupted. Check the chip before deciding whether to retry.");
            NoJob=Text("当前没有可以烧录的任务。", "No chip is ready for programming.");
            NoRunningJob=Text("当前没有正在运行的任务。", "There is no active task.");
            CannotReset=Text("正在写入，不能重置。", "Wait for the write to finish before resetting.");
            BadId=Text("流程编号错误。", "Invalid workflow ID.");
            BadDigest=Text("固件指纹无效。", "Invalid firmware fingerprint.");
            FileSizeError=Text(" 为空或超过单文件上限 512 MB。", " is empty or larger than 512 MB.");
            ChangedLength=Text("文件长度有变化，请重新添加 ", "The file changed in size. Add it again · ");
            WrongLength=Text("固件长度不符，请重新添加 ", "Unexpected firmware length. Add the file again · ");
            PackageHashError=Text("固件校验不符，请重新导出流程包。", "Firmware checksum mismatch. Export the workflow package again.");
            UnsupportedFile=Text("不支持 ", "Unsupported file · ");
            SupportedFormats=Text("，请选择 HEX、BIN、ELF 或 S-Record 固件。", ". Select a HEX, BIN, ELF or S-Record file.");
            MissingFile=Text(" 缺失或内容已变化，请重新添加。", " is missing or has changed. Add it again.");
            OversizePackage=Text("固件总大小超过流程包上限 4 GB，请拆分为多个流程。", "The package exceeds 4 GB. Split it into smaller workflows.");
            NoManifest=Text("没有找到可用的流程信息。", "No valid workflow manifest found.");
            BadPackage=Text("流程包中的固件长度不符或总大小超过 4 GB。", "Firmware length mismatch or total size exceeds 4 GB.");

            // Native device selector
            NoPicker=Text("当前 DLL 不支持设备选择。", "The current DLL does not support device selection.");
            MissingCommander=Text("未找到 J-Link Commander。", "J-Link Commander was not found.");
            MissingDll=Text("未找到与 Commander 配套的 J-Link DLL。", "The J-Link DLL is missing from the Commander directory.");
            MissingDeviceName=Text("J-Link 未返回有效的设备名称。", "J-Link did not return a valid device name.");
            BadDeviceName=Text("无法识别设备名称。", "Unrecognized device name.");

            // Dialogs
            CloseDialog=Text("关闭弹窗", "Close dialog");
            Cancel=Text("取消", "Cancel");
            GotIt=Text("知道了", "OK");
            LinkSpeed=Text("接口速度", "Interface speed");
            UsbProbe=Text("USB 探针", "USB probe");
            Confirm=Text("确定", "OK");
            MissingCatalog=Text("未读取到 J-Link 型号库", "Device catalog unavailable");
            SpecifyCommander=Text("请在设置中选择 SEGGER 安装目录下的 JLink.exe，然后重新检测。", "Select JLink.exe from your SEGGER installation in Settings and scan again.");
            SearchHint=Text("输入芯片型号、厂商或内核，例如 STM32F103C8", "Search by model, vendor or core, e.g. STM32F103C8");
            NoDevices=Text("没有匹配的型号，请缩短关键词。", "No matches. Try a shorter search.");
            RecentFirst=Text("最近使用优先   ·   ", "Recent first   ·   ");
            DevicesAndAliases=Text(" 个型号及别名", " devices and aliases");
            ResultLimit=Text("仅显示前 120 项，请继续输入以缩小范围。", "Showing the first 120 matches. Type more to narrow the list.");
            MatchCount=Text("找到 {0} 个匹配型号", "Matches · {0}");
            DeviceSearch=Text("快速查找型号", "Find a device");
            NativeDialog=Text("原厂窗口", "SEGGER picker");
            UseModel=Text("选用型号", "Use model");
            Browse=Text("浏览", "Browse");
            BrowseCommander=Text("选择 SEGGER J-Link Commander", "Select SEGGER J-Link Commander");
            AutoProbe=Text("自动选择唯一的 USB 探针", "Auto-select when exactly one USB probe is connected");
            Disconnected=Text("   ·   未连接", "   ·   Offline");
            DeviceTimeout=Text("单片烧录超时（30 – 1800 秒）", "Timeout per chip (30–1800 seconds)");
            ChipDone=Text("单片成功", "Chip ready");
            BatchDone=Text("整轮完成", "Batch done");
            Failed=Text("失败", "Failed");
            FindAutomatically=Text("自动查找", "Auto-detect");
            TestSound=Text("试听提示音", "Preview sounds");
            Settings=Text("设置", "Settings");
            SaveSettings=Text("保存设置", "Save settings");
            InvalidCommander=Text("请选择有效的 JLink.exe，留空则自动查找。", "Choose a valid JLink.exe or leave the field blank for auto-detection.");
            InvalidTimeout=Text("请填写 30 到 1800 之间的秒数。", "Enter a timeout between 30 and 1800 seconds.");
            LogCaption=Text("当前会话   ·   完整日志按日期保存在本机", "Current session   ·   Daily logs are stored locally");
            CopyLog=Text("复制日志", "Copy log");
            Copied=Text("已复制当前日志。", "Session log copied.");
            ClipboardBusy=Text("剪贴板正忙，请重试。", "The clipboard is busy. Try again.");
            FlashLog=Text("烧录日志", "Flash log");
            OpenLogFolder=Text("打开日志目录", "Open log folder");
            Close=Text("关闭", "Close");

            // Commander
            AddFirmwareHint=Text("请先添加固件。", "Add a firmware file first.");
            ChooseModelHint=Text("请为当前固件选择单片机型号。", "Choose a chip model for this file.");
            MissingModelInDb=Text("当前 J-Link 设备库中没有此型号，请重新选择。", "Model not found in the J-Link catalog. Select a different device.");
            EnterHexAddress=Text("请填写有效的十六进制 BIN 起始地址。", "Enter a valid hexadecimal BIN start address.");
            OutsideFlash=Text("BIN 范围超出该型号的 Flash 区域，请核对地址、型号和大小。", "BIN exceeds the mapped flash area. Check the address, model and file size.");
            AddressOverflow=Text("BIN 末地址超出 32 位范围。", "The BIN end address exceeds 32 bits.");
            LaunchFailed=Text("未能启动 J-Link Commander。", "Could not start J-Link Commander.");
            LocateCommander=Text("未找到 JLink.exe，请在设置中选择 SEGGER 安装目录下的程序。", "JLink.exe not found. Choose it from your SEGGER installation in Settings.");
            ScanFailed=Text("读取 J-Link 信息失败，请检查 Commander 路径和版本。", "Could not read J-Link information. Check the Commander path and version.");
            CatalogFailed=Text("无法读取型号库，请检查 Commander 版本。", "Cannot read the device catalog. Check the Commander version.");
            UnsupportedFormat=Text("不支持的文件格式。", "Unsupported file format.");
            InvalidBinAddress=Text("BIN 起始地址无效。", "Invalid BIN start address.");
            InvalidArguments=Text("设备、接口、速度或探针参数无效。", "Invalid device, interface, speed or probe.");
            Timeout=Text("操作超时，芯片状态未知。请检查供电和连接后重试。", "Timed out. Chip state unknown. Check power and connections before retrying.");
            LowVoltage=Text("目标电压过低，请检查单片机供电和 VTref。", "Target voltage too low. Check chip power and VTref.");
            LinkFailed=Text("连接失败，请核对供电、接线、型号和接口速度。", "Connection failed. Check power, wiring, model and interface speed.");
            VerifyFailed=Text("写入或校验失败，请查看烧录日志。", "Write or verification failed. Check the flash log.");
            CommanderError=Text("Commander 报告错误，已停在当前片。请查看烧录日志。", "Commander reported an error. Stopped on the current chip. Check the log.");
            NoSuccessReceipt=Text("未收到完整的写入成功回执，请核对日志和芯片。", "Missing a complete write confirmation. Check the log and chip.");
            WriteSuccess=Text("写入成功", "Write successful");
            CheckPath=Text("找不到 JLink.exe，请检查设置。", "JLink.exe not found. Check Settings.");
            SelectProbeHint=Text("请先选择 USB 探针。", "Select a USB probe first.");
            MissingPinnedProbe=Text("指定的 USB 探针未连接。请重新连接或在设置中选择探针。", "Selected USB probe unavailable. Reconnect it or select one in Settings.");
            ChangedDigest=Text("固件指纹不符，写入已取消。", "Firmware fingerprint mismatch. Write canceled.");

            // Workflow library
            WorkflowCreated=Text("新流程已创建。", "New workflow created.");
            WorkflowOpened=Text("已打开流程 · ", "Workflow opened · ");
            SavePlanFailed=Text("无法保存流程", "Could not save workflow");
            CopySuffix=Text(" 副本", " copy");
            WorkflowName=Text("流程名称", "Workflow name");
            NameLength=Text("请填写 1 到 60 个字符的流程名称。", "Enter a name between 1 and 60 characters.");
            DuplicateName=Text("已有同名流程，请换一个名称。", "A workflow with that name exists. Choose another name.");
            CopyWorkflow=Text("复制流程", "Duplicate workflow");
            Rename=Text("重命名", "Rename");
            Import=Text("导入流程包", "Import package");
            Export=Text("导出流程包", "Export package");
            ExportWithFiles=Text("导出包含固件的流程包", "Export workflow with firmware");
            PackageFilter=Text("芯序流程包|*.xflow", "ChipFlow workflow|*.xflow");
            Exported=Text("已导出流程包 · ", "Package exported · ");
            ExportFailed=Text("导出失败", "Export failed");
            OpenPackage=Text("打开芯序流程包", "Open ChipFlow workflow");
            ImportFailed=Text("导入失败", "Import failed");
            WorkflowQuery=Text("查找流程名称或芯片型号", "Search by workflow name or chip model");
            WorkflowCount=Text("共 {0} 个流程", "Workflows · {0}");
            UnreadableCount=Text("   ·   有 {0} 个流程文件无法读取", "   ·   Unreadable files · {0}");
            LibraryEmpty=Text("还没有流程", "No workflows yet");
            LibraryEmptyHint=Text("添加固件或导入流程包，就能在这里切换流程。", "Add firmware or import a package to see a workflow here.");
            OpenFailed=Text("打开流程失败", "Could not open workflow");
            Open=Text("打开流程", "Open");
            Delete=Text("删除", "Delete");
            DeleteWorkflow=Text("删除这个流程？", "Delete this workflow?");
            DeletePrompt=Text("”将从流程库中删除。已导出的流程包不受影响。", "” will be removed from the library. Exported packages are unaffected.");
            ConfirmDelete=Text("确认删除", "Delete workflow");
            Removed=Text("已从流程库删除 · ", "Removed from the library · ");
            DeleteFailed=Text("删除失败", "Delete failed");
            NoWorkflows=Text("没有找到匹配的流程", "No matching workflows");
            TryAnotherQuery=Text("请试试其他名称或型号。", "Try a different name or model.");
            Library=Text("流程库", "Library");

            // Main window
            AlreadyRunning=Text("芯序已在运行。", "ChipFlow is already running.");
            AppName=Text("芯序", "ChipFlow");
            Fault=Text("发生异常 · ", "Unexpected error · ");
            OperationFailed=Text("芯序 · 操作未完成", "ChipFlow · Operation failed");
            StartupFailed=Text("芯序 · 启动失败", "ChipFlow · Startup failed");
            DefaultSettings=Text("设置读取失败，已使用默认值。", "Could not load settings. Defaults are in use.");
            SessionWarning=Text("上次工作区无法恢复。可从流程库重新打开流程。\n", "Cannot restore the last workspace. Reopen a workflow from the library.\n");
            WindowTitle=Text("芯序  ·  J-Link 顺序烧录", "ChipFlow  ·  J-Link sequential programmer");
            WaitToClose=Text("正在处理，请等待当前任务结束后再关闭。", "A task is running. Wait for it to finish before closing.");
            QuitUnsaved=Text("工作区未能保存。仍要退出吗？", "Could not save the workspace. Exit anyway?");
            WorkspaceNote=Text("工作区提示", "Workspace notice");
            Subtitle=Text("J-Link 顺序烧录", "J-Link sequential programmer");
            ScanUsb=Text("重新检测 USB 探针", "Rescan USB probes");
            Sound=Text("提示音", "Sound");
            Minimize=Text("最小化", "Minimize");
            Maximize=Text("最大化或还原", "Maximize or restore");
            SwitchFlow=Text("切换流程", "Switch workflow");
            LibraryHint=Text("打开、导入或管理流程   Ctrl+O", "Open, import or manage workflows   Ctrl+O");
            New=Text("新建", "New");
            NewHint=Text("新建流程   Ctrl+N", "New workflow   Ctrl+N");
            WorkflowActions=Text("更多流程操作", "Workflow actions");
            FlashSettings=Text("烧录配置", "Flash setup");
            SharedHint=Text("每片使用同一型号", "Use one model for the whole batch");
            SeparateHint=Text("为每一项单独选择型号", "Choose a model for each chip");
            QuickSearch=Text("快速查找", "Quick search");
            RecentHint=Text("从本机 J-Link 型号库搜索 / 最近使用", "Search installed J-Link devices or recent selections");
            ChooseModel=Text("选择单片机型号", "Select a chip model");
            Interface=Text("调试接口", "Interface");
            Speed=Text("速度  ·  kHz", "Speed  ·  kHz");
            BinOnly=Text("仅 BIN 需要", "BIN only");
            ResetAddress=Text("还原型号默认地址", "Restore device default address");
            RunAfter=Text("烧录后运行", "Run after flashing");
            RunHint=Text("成功后复位并运行程序", "Reset the chip and run the program after a successful write");
            Done=Text("已完成", "Done");
            EndHint=Text("停止本批并返回队列编辑", "End this batch and return to the queue");
            LogHint=Text("查看本次运行日志   Ctrl+L", "Show session log   Ctrl+L");

            // Queue
            FileFilter=Text("固件文件|*.hex;*.bin;*.elf;*.mot;*.s;*.s19;*.s37;*.srec|Intel HEX|*.hex|二进制文件|*.bin|ELF|*.elf|S-Record|*.s19;*.s37;*.srec;*.mot;*.s", "Firmware|*.hex;*.bin;*.elf;*.mot;*.s;*.s19;*.s37;*.srec|Intel HEX|*.hex|Binary|*.bin|ELF|*.elf|S-Record|*.s19;*.s37;*.srec;*.mot;*.s");
            Queue=Text("固件队列", "Firmware queue");
            ClearQueue=Text("清空", "Clear");
            AddFiles=Text("添加固件", "Add files");
            AddHint=Text("添加一个或多个固件   Ctrl+I", "Add one or more files   Ctrl+I");
            DropFiles=Text("拖入固件文件", "Drop firmware files here");
            Formats=Text("支持 HEX、BIN、ELF 和 S-Record", "HEX, BIN, ELF and S-Record");
            RowNumber=Text("序号", "No.");
            FileName=Text("固件名称", "Firmware file");
            Status=Text("状态", "Status");
            DragHint=Text("拖动固件可调整顺序", "Drag files to reorder");
            UpHint=Text("上移   Alt+↑", "Move up   Alt+↑");
            DownHint=Text("下移   Alt+↓", "Move down   Alt+↓");
            RemoveHint=Text("移除所选固件   Delete", "Remove selected file   Delete");
            Replace=Text("替换固件", "Replace file");
            QueueFull=Text("队列已满", "Queue full");
            QueueLimit=Text("单个流程最多包含 1,000 片。", "A workflow can hold up to 1,000 chips.");
            Replaced=Text("已替换固件 · ", "File replaced · ");
            Added=Text("已添加 ", "Files added · ");
            AddedHint=Text(" 个固件，按队列顺序逐片烧录。", ". Chips will be flashed in queue order.");
            AddFailed=Text("添加失败", "Could not add firmware");
            ConfirmClear=Text("清空固件队列？", "Clear the firmware queue?");
            ClearPrompt=Text("将从当前流程移除 ", "Files to remove from this workflow · ");
            ClearDetail=Text(" 个固件。流程名称和配置会保留。", ". The name and settings will stay in place.");
            ClearAll=Text("清空队列", "Clear queue");
            Up=Text("上移", "Move up");
            Down=Text("下移", "Move down");
            Duplicate=Text("复制为下一片", "Copy to next chip");
            Remove=Text("移除固件", "Remove file");
            OrderLocked=Text("本批进行中，队列顺序已锁定", "Batch active · Queue order locked");
            OrderHint=Text("拖动行调整顺序   ·   每行对应一片单片机", "Drag to reorder   ·   One row per chip");
            NeedsAddress=Text("待填地址", "No address");
            Writing=Text("烧录中", "Writing");
            Swap=Text("待换片", "Swap");
            NeedsSetup=Text("待设置", "Setup");
            Check=Text("待检查", "Check");
            Ready=Text("待烧录", "Ready");
            FileActions=Text("固件操作", "File actions");

            // Accessibility
            On=Text("开", "On");
            Off=Text("关", "Off");
        }
    }
}
