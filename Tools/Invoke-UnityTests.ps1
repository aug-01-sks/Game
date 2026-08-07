[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("EditMode", "PlayMode")]
    [string]$Platform,

    [string]$EditorPath,
    [string]$ProjectPath,
    [string]$ResultsDirectory,

    [ValidateRange(1, 86400)]
    [int]$TimeoutSeconds = 1800
)

$ErrorActionPreference = "Stop"
$taskEditorEnvironmentVariable = "RPG_UNITY_EDITOR_PATH"
. (Join-Path $PSScriptRoot "UnityTestResult.ps1")

if ([Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT -and $null -eq ("UnityTestProcessJob" -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

public sealed class UnityTestProcessJob : IDisposable
{
    private const uint JobObjectLimitKillOnJobClose = 0x00002000;
    private IntPtr handle;

    public UnityTestProcessJob()
    {
        handle = CreateJobObject(IntPtr.Zero, null);
        if (handle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        JOBOBJECT_EXTENDED_LIMIT_INFORMATION limits = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
        limits.BasicLimitInformation.LimitFlags = JobObjectLimitKillOnJobClose;
        int size = Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
        IntPtr buffer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(limits, buffer, false);
            if (!SetInformationJobObject(handle, 9, buffer, (uint)size))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        catch
        {
            Dispose();
            throw;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public bool TryAssign(Process process)
    {
        return AssignProcessToJobObject(handle, process.Handle);
    }

    public void Dispose()
    {
        if (handle != IntPtr.Zero)
        {
            CloseHandle(handle);
            handle = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateJobObject(IntPtr securityAttributes, string name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr job, int informationClass, IntPtr information, uint informationLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
'@
}

function Stop-UnityTestRun {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Message,
        [int]$Code = 1
    )

    [Console]::Error.WriteLine("ERROR: $Message")
    exit $Code
}

function ConvertTo-NativeProcessArgument {
    param(
        [AllowEmptyString()]
        [string]$Argument
    )

    if ($Argument.Length -gt 0 -and $Argument -notmatch '[\s"]') {
        return $Argument
    }

    $builder = New-Object System.Text.StringBuilder
    [void]$builder.Append('"')
    $backslashCount = 0
    foreach ($character in $Argument.ToCharArray()) {
        if ($character -eq '\') {
            $backslashCount++
            continue
        }

        if ($character -eq '"') {
            [void]$builder.Append(('\' * (($backslashCount * 2) + 1)))
            [void]$builder.Append('"')
        }
        else {
            [void]$builder.Append(('\' * $backslashCount))
            [void]$builder.Append($character)
        }

        $backslashCount = 0
    }

    [void]$builder.Append(('\' * ($backslashCount * 2)))
    [void]$builder.Append('"')
    return $builder.ToString()
}

function Stop-UnityProcessTree {
    param(
        [Parameter(Mandatory = $true)]
        [System.Diagnostics.Process]$Process
    )

    try {
        if ($Process.HasExited) {
            return
        }
    }
    catch {
        return
    }

    if ([Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT) {
        $taskKillPath = Join-Path $env:SystemRoot "System32/taskkill.exe"
        if (Test-Path -LiteralPath $taskKillPath -PathType Leaf) {
            try {
                & $taskKillPath /PID $Process.Id /T /F *> $null
            }
            catch {
                # Fall through to the direct kill below if taskkill is unavailable or denied.
            }
        }
    }
    else {
        $killTreeMethod = $Process.GetType().GetMethod("Kill", [type[]]@([bool]))
        if ($null -ne $killTreeMethod) {
            [void]$killTreeMethod.Invoke($Process, @($true))
        }
    }

    try {
        if (-not $Process.HasExited) {
            $Process.Kill()
        }
        [void]$Process.WaitForExit(5000)
    }
    catch {
        # The process may have exited between the state check and termination.
    }
}

if ([string]::IsNullOrWhiteSpace($ProjectPath)) {
    $ProjectPath = Split-Path -Parent $PSScriptRoot
}

$resolvedProjectPath = [System.IO.Path]::GetFullPath($ProjectPath)
if (-not (Test-Path -LiteralPath (Join-Path $resolvedProjectPath "Assets") -PathType Container)) {
    Stop-UnityTestRun "Unity project path is invalid: $resolvedProjectPath" 10
}

if ([string]::IsNullOrWhiteSpace($EditorPath)) {
    $EditorPath = [Environment]::GetEnvironmentVariable($taskEditorEnvironmentVariable)
}

if ([string]::IsNullOrWhiteSpace($EditorPath)) {
    Stop-UnityTestRun "Unity Editor path is required. Pass -EditorPath or set $taskEditorEnvironmentVariable." 11
}

$resolvedEditorPath = [System.IO.Path]::GetFullPath($EditorPath)
if (-not (Test-Path -LiteralPath $resolvedEditorPath -PathType Leaf)) {
    Stop-UnityTestRun "Unity Editor executable was not found: $resolvedEditorPath" 11
}

$unityLockFile = Join-Path $resolvedProjectPath "Temp/UnityLockfile"
if (Test-Path -LiteralPath $unityLockFile -PathType Leaf) {
    Stop-UnityTestRun "Unity project is locked by another Editor process: $unityLockFile" 12
}

if ([string]::IsNullOrWhiteSpace($ResultsDirectory)) {
    $ResultsDirectory = Join-Path $resolvedProjectPath "TestResults"
}

$resolvedResultsDirectory = [System.IO.Path]::GetFullPath($ResultsDirectory)
New-Item -ItemType Directory -Path $resolvedResultsDirectory -Force | Out-Null

$resultPath = Join-Path $resolvedResultsDirectory "$Platform-results.xml"
$logPath = Join-Path $resolvedResultsDirectory "$Platform.log"
$expectedAssemblyName = Get-ExpectedUnityTestAssemblyName -Platform $Platform
foreach ($stalePath in @($resultPath, $logPath)) {
    if (Test-Path -LiteralPath $stalePath -PathType Leaf) {
        Remove-Item -LiteralPath $stalePath -Force
    }
}

$unityArguments = @(
    "-batchmode",
    "-nographics",
    "-projectPath", $resolvedProjectPath,
    "-runTests",
    "-testPlatform", $Platform,
    "-assemblyNames", $expectedAssemblyName,
    "-testResults", $resultPath,
    "-logFile", $logPath
)

Write-Host "Running Unity $Platform tests with $resolvedEditorPath"
$unityProcess = $null
$unityJob = $null
try {
    if ([Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT) {
        $unityJob = New-Object UnityTestProcessJob
    }
    $nativeArgumentList = @($unityArguments | ForEach-Object { ConvertTo-NativeProcessArgument ([string]$_) })
    $nativeArguments = $nativeArgumentList -join " "
    $unityProcess = Start-Process -FilePath $resolvedEditorPath -ArgumentList $nativeArguments -PassThru
    if ($null -ne $unityJob -and -not $unityJob.TryAssign($unityProcess)) {
        $unityJob.Dispose()
        $unityJob = $null
    }
}
catch {
    if ($null -ne $unityJob) {
        $unityJob.Dispose()
    }
    Stop-UnityTestRun "Unity failed to start: $($_.Exception.Message)" 13
}

if (-not $unityProcess.WaitForExit($TimeoutSeconds * 1000)) {
    if ($null -ne $unityJob) {
        $unityJob.Dispose()
        $unityJob = $null
    }
    Stop-UnityProcessTree $unityProcess
    Stop-UnityTestRun "Unity $Platform tests exceeded the ${TimeoutSeconds}-second timeout and the Editor process tree was terminated. See $logPath" 21
}

if ($null -ne $unityJob) {
    $unityJob.Dispose()
    $unityJob = $null
}

$unityExitCode = $unityProcess.ExitCode

if (-not (Test-Path -LiteralPath $logPath -PathType Leaf)) {
    Stop-UnityTestRun "Unity did not create the expected log: $logPath" 14
}

$logText = Get-Content -LiteralPath $logPath -Raw
$fatalLogPatterns = [ordered]@{
    "compilation error" = "(?im)(^|\s)error\s+CS\d+|Compilation failed|Scripts have compiler errors|compile errors? have to be fixed"
    "Missing Script" = "(?im)The referenced script .* is missing|Missing Script|The referenced script on this Behaviour"
    "unhandled exception" = "(?im)Unhandled Exception|FATAL UNHANDLED EXCEPTION|Aborting batchmode due to failure"
}

foreach ($entry in $fatalLogPatterns.GetEnumerator()) {
    if ([regex]::IsMatch($logText, $entry.Value)) {
        Stop-UnityTestRun "Unity log contains $($entry.Key). See $logPath" 15
    }
}

if (-not (Test-Path -LiteralPath $resultPath -PathType Leaf)) {
    Stop-UnityTestRun "Unity did not create NUnit XML results. Exit code: $unityExitCode. See $logPath" 16
}

try {
    [xml]$resultXml = Get-Content -LiteralPath $resultPath -Raw
}
catch {
    Stop-UnityTestRun "Unity test result XML is malformed: $resultPath. $($_.Exception.Message)" 17
}

try {
    $summary = Get-UnityTestResultSummary $resultXml
}
catch {
    Stop-UnityTestRun "Unsupported NUnit XML root in $resultPath" 17
}

try {
    $assemblySummary = Get-UnityTestAssemblySummary $resultXml $expectedAssemblyName
}
catch {
    Stop-UnityTestRun "$($_.Exception.Message). See $resultPath" 19
}

if ($summary.Failed -ne 0 -or -not $summary.ResultAccepted -or $summary.Inconclusive -ne 0) {
    Stop-UnityTestRun "Unity $Platform tests failed: failed=$($summary.Failed), inconclusive=$($summary.Inconclusive). See $resultPath and $logPath" 18
}

if ($summary.Total -le 0 -or $summary.Passed -le 0) {
    Stop-UnityTestRun "Unity reported zero passing $Platform tests; tests may be undiscovered, skipped, or inconclusive." 19
}

if (-not (Test-UnityTestResultSummary $assemblySummary)) {
    Stop-UnityTestRun "Unity did not run passing tests from expected assembly ${expectedAssemblyName}: total=$($assemblySummary.Total), passed=$($assemblySummary.Passed), failed=$($assemblySummary.Failed), inconclusive=$($assemblySummary.Inconclusive), skipped=$($assemblySummary.Skipped)." 19
}

if ($unityExitCode -ne 0) {
    Stop-UnityTestRun "Unity exited with code $unityExitCode despite producing results. See $resultPath and $logPath" 20
}

Write-Host "Unity $Platform tests passed in ${expectedAssemblyName}: total=$($assemblySummary.Total), passed=$($assemblySummary.Passed), skipped=$($assemblySummary.Skipped), failed=0"
Write-Host "Results: $resultPath"
Write-Host "Log: $logPath"
exit 0
