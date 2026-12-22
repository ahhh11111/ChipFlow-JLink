param(
    [string] $OutDir,
    [switch] $Tests,
    [switch] $UiTests,
    [switch] $PickerTest
)
$ErrorActionPreference = 'Stop'
$net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $net 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw 'Install .NET Framework 4.8 on 64-bit Windows.' }
if (-not $OutDir) { $OutDir = Join-Path $PSScriptRoot 'bin' }
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
$OutDir = (Resolve-Path -LiteralPath $OutDir).Path
$refs = @('/nologo', '/codepage:65001', '/optimize+', '/platform:x64', "/lib:$net\WPF",
    '/r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Xml.Linq.dll,System.IO.Compression.dll')
function Invoke-ChipFlowCompiler([string[]] $Parameters) {
    & $csc @refs @Parameters
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
}
function Invoke-ChipFlowTool([string] $Tool, [string[]] $Parameters = @()) {
    & $Tool @Parameters
    if ($LASTEXITCODE -ne 0) { throw "Tool failed: $Tool" }
}
Push-Location -LiteralPath $PSScriptRoot
try {
    $locale = 'src\Locales\Strings.cs'
    $icon = Join-Path $OutDir 'app.ico'
    $generator = Join-Path $OutDir 'IconGen.exe'
    Invoke-ChipFlowCompiler @('/target:exe', "/out:$generator", $locale, 'src\Ui.cs', 'src\Art.cs', 'tests\IconGen.cs')
    Invoke-ChipFlowTool $generator @($icon)

    $files = (Get-ChildItem -LiteralPath 'src' -Filter '*.cs' -File | Sort-Object Name).FullName
    $app = Join-Path $OutDir 'ChipFlow.exe'
    $common = @('/resource:src\Styles.xaml,Styles.xaml', '/win32manifest:src\ChipFlow.manifest', "/win32icon:$icon", $locale) + $files
    Invoke-ChipFlowCompiler (@('/target:winexe', "/out:$app") + $common)
    Write-Host "Built $app (zh-CN + en)"
    if ($Tests -or $UiTests) {
        $stub = Join-Path $OutDir 'StubCommander.exe'
        Invoke-ChipFlowCompiler @('/target:exe', "/out:$stub", 'tests\StubCommander.cs')
    }
    if ($Tests) {
        $runner = Join-Path $OutDir 'CoreTests.exe'
        Invoke-ChipFlowCompiler @('/target:exe', "/out:$runner", $locale, 'src\Core.cs', 'src\SwapDetector.cs', 'src\Engine.cs', 'src\SwdClock.cs', 'tests\CoreTests.cs')
        Invoke-ChipFlowTool $runner @($stub)
    }
    if ($PickerTest) {
        $picker = Join-Path $OutDir 'NativeTests.exe'
        Invoke-ChipFlowCompiler @('/target:exe', "/out:$picker", $locale, 'src\Core.cs', 'src\SwapDetector.cs', 'src\Engine.cs', 'src\SwdClock.cs', 'src\DevicePicker.cs', 'tests\NativeTests.cs')
        Invoke-ChipFlowTool $picker
    }
    if ($UiTests) {
        $runner = Join-Path $OutDir 'UiTests.exe'
        Invoke-ChipFlowCompiler (@('/target:exe', "/out:$runner", '/main:ChipFlow.MainShell', '/define:WINDOW_TESTS', 'tests\UiTests.cs') + $common)
        Invoke-ChipFlowTool $runner @($OutDir)
        Invoke-ChipFlowTool $runner @($OutDir, 'en')
    }
} finally {
    Pop-Location
}
