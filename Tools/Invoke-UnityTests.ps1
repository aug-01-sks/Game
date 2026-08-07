[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("EditMode", "PlayMode")]
    [string]$Platform,

    [string]$EditorPath,
    [string]$ProjectPath,
    [string]$ResultsDirectory
)

$ErrorActionPreference = "Stop"
$taskEditorEnvironmentVariable = "RPG_UNITY_EDITOR_PATH"
. (Join-Path $PSScriptRoot "UnityTestResult.ps1")

function Stop-UnityTestRun {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Message,
        [int]$Code = 1
    )

    [Console]::Error.WriteLine("ERROR: $Message")
    exit $Code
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
try {
    & $resolvedEditorPath @unityArguments
    $unityExitCode = $LASTEXITCODE
}
catch {
    Stop-UnityTestRun "Unity failed to start: $($_.Exception.Message)" 13
}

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
