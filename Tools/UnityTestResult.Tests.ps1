$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "UnityTestResult.ps1")

function Assert-Equal {
    param($Expected, $Actual, [string]$Message)
    if ($Expected -ne $Actual) {
        throw "$Message Expected=$Expected Actual=$Actual"
    }
}

function Assert-ThrowsContaining {
    param([scriptblock]$Action, [string]$ExpectedMessage, [string]$Message)

    try {
        & $Action
    }
    catch {
        if ($_.Exception.Message -notlike "*$ExpectedMessage*") {
            throw "$Message Expected exception containing '$ExpectedMessage' but got '$($_.Exception.Message)'"
        }

        return
    }

    throw "$Message Expected an exception, but no exception was thrown."
}

function Assert-Contains {
    param([string]$Expected, [string]$Actual, [string]$Message)
    if (-not $Actual.Contains($Expected)) {
        throw "$Message Expected text containing '$Expected'. Actual='$Actual'"
    }
}

function Assert-SequenceEqual {
    param([object[]]$Expected, [object[]]$Actual, [string]$Message)
    Assert-Equal $Expected.Count $Actual.Count "$Message Argument count differs."
    for ($index = 0; $index -lt $Expected.Count; $index++) {
        Assert-Equal $Expected[$index] $Actual[$index] "$Message Argument $index differs."
    }
}

[xml]$allSkipped = '<test-run result="Passed" total="2" passed="0" failed="0" inconclusive="0" skipped="2" />'
$allSkippedSummary = Get-UnityTestResultSummary $allSkipped
Assert-Equal $false (Test-UnityTestResultSummary $allSkippedSummary) "All-skipped NUnit 3 XML must fail."

[xml]$mixed = '<test-run result="Passed" total="2" passed="1" failed="0" inconclusive="0" skipped="1" />'
$mixedSummary = Get-UnityTestResultSummary $mixed
Assert-Equal $true (Test-UnityTestResultSummary $mixedSummary) "A passing run may contain skipped tests."

[xml]$inconclusive = '<test-run result="Passed" total="1" passed="0" failed="0" inconclusive="1" skipped="0" />'
$inconclusiveSummary = Get-UnityTestResultSummary $inconclusive
Assert-Equal $false (Test-UnityTestResultSummary $inconclusiveSummary) "Inconclusive-only NUnit 3 XML must fail."

[xml]$legacySkipped = '<test-results total="2" failures="0" errors="0" not-run="2" inconclusive="0" />'
$legacySkippedSummary = Get-UnityTestResultSummary $legacySkipped
Assert-Equal $false (Test-UnityTestResultSummary $legacySkippedSummary) "All-skipped legacy NUnit XML must fail."

Assert-Equal "Rpg.Tests.EditMode" (Get-ExpectedUnityTestAssemblyName -Platform "EditMode") "EditMode must target its dedicated test assembly."
Assert-Equal "Rpg.Tests.PlayMode" (Get-ExpectedUnityTestAssemblyName -Platform "PlayMode") "PlayMode must target its dedicated test assembly."

[xml]$expectedAssemblyPassed = @'
<test-run result="Passed" total="2" passed="2" failed="0" inconclusive="0" skipped="0">
  <test-suite type="TestSuite" name="Unity Test Framework" result="Passed" total="2" passed="2" failed="0" inconclusive="0" skipped="0">
    <test-suite type="Assembly" name="Rpg.Tests.EditMode.dll" fullname="D:\project\Library\ScriptAssemblies\Rpg.Tests.EditMode.dll" result="Passed" total="2" passed="2" failed="0" inconclusive="0" skipped="0" />
  </test-suite>
</test-run>
'@
$expectedAssemblySummary = Get-UnityTestAssemblySummary $expectedAssemblyPassed "Rpg.Tests.EditMode"
Assert-Equal 2 $expectedAssemblySummary.Total "The expected assembly suite total must be parsed."
Assert-Equal $true (Test-UnityTestResultSummary $expectedAssemblySummary) "A passing expected assembly suite must be accepted."

[xml]$expectedAssemblyMissing = '<test-run result="Passed" total="0" passed="0" failed="0" inconclusive="0" skipped="0" />'
Assert-ThrowsContaining {
    Get-UnityTestAssemblySummary $expectedAssemblyMissing "Rpg.Tests.EditMode"
} "Rpg.Tests.EditMode" "A missing expected assembly suite must fail."

[xml]$otherAssemblyPassed = @'
<test-run result="Passed" total="1" passed="1" failed="0" inconclusive="0" skipped="0">
  <test-suite type="Assembly" name="Other.Tests.dll" fullname="Other.Tests" result="Passed" total="1" passed="1" failed="0" inconclusive="0" skipped="0" />
</test-run>
'@
Assert-Equal $true (Test-UnityTestResultSummary (Get-UnityTestResultSummary $otherAssemblyPassed)) "The fixture must prove the old global summary would pass."
Assert-ThrowsContaining {
    Get-UnityTestAssemblySummary $otherAssemblyPassed "Rpg.Tests.EditMode"
} "Rpg.Tests.EditMode" "Passing tests from another assembly must not satisfy the expected assembly gate."

[xml]$expectedAssemblySkipped = @'
<test-run result="Passed" total="2" passed="1" failed="0" inconclusive="0" skipped="1">
  <test-suite type="Assembly" name="Other.Tests.dll" fullname="Other.Tests" result="Passed" total="1" passed="1" failed="0" inconclusive="0" skipped="0" />
  <test-suite type="Assembly" name="Rpg.Tests.EditMode.dll" fullname="Rpg.Tests.EditMode" result="Passed" total="1" passed="0" failed="0" inconclusive="0" skipped="1" />
</test-run>
'@
$expectedAssemblySkippedSummary = Get-UnityTestAssemblySummary $expectedAssemblySkipped "Rpg.Tests.EditMode"
Assert-Equal $false (Test-UnityTestResultSummary $expectedAssemblySkippedSummary) "An all-skipped expected assembly must fail even when another assembly passes."

$workspaceRoot = [System.IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$allowedTestRoot = [System.IO.Path]::GetFullPath((Join-Path $workspaceRoot "Temp")) + [System.IO.Path]::DirectorySeparatorChar
$testRoot = [System.IO.Path]::GetFullPath((Join-Path $allowedTestRoot "UnityWrapperProcessTests-$PID-$([guid]::NewGuid().ToString('N'))"))
if (-not $testRoot.StartsWith($allowedTestRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to create wrapper test artifacts outside $allowedTestRoot"
}

$fakeProjectPath = Join-Path $testRoot "Project With Spaces"
$fakeEditorDirectory = Join-Path $testRoot "Fake Editor With Spaces"
$fakeEditorPath = Join-Path $fakeEditorDirectory "FakeUnityEditor.exe"
$wrapperPath = Join-Path $PSScriptRoot "Invoke-UnityTests.ps1"
$powerShellPath = (Get-Process -Id $PID).Path
$originalFakeMode = $env:RPG_FAKE_UNITY_MODE
$originalFakeArgumentsPath = $env:RPG_FAKE_UNITY_ARGUMENTS_PATH
$originalFakePidPath = $env:RPG_FAKE_UNITY_PID_PATH

function Invoke-UnityWrapperCase {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Name,

        [Parameter(Mandatory = $true)]
        [ValidateSet("EditMode", "PlayMode")]
        [string]$Platform,

        [Parameter(Mandatory = $true)]
        [string]$Mode,

        [int]$TimeoutSeconds = 5
    )

    $caseRoot = Join-Path $testRoot $Name
    $resultsPath = Join-Path $caseRoot "Results With Spaces"
    $argumentsPath = Join-Path $caseRoot "captured arguments.txt"
    $pidPath = Join-Path $caseRoot "process ids.txt"
    New-Item -ItemType Directory -Path $caseRoot -Force | Out-Null

    $env:RPG_FAKE_UNITY_MODE = $Mode
    $env:RPG_FAKE_UNITY_ARGUMENTS_PATH = $argumentsPath
    $env:RPG_FAKE_UNITY_PID_PATH = $pidPath
    $previousErrorActionPreference = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $output = & $powerShellPath -NoProfile -ExecutionPolicy Bypass -File $wrapperPath `
            -Platform $Platform `
            -EditorPath $fakeEditorPath `
            -ProjectPath $fakeProjectPath `
            -ResultsDirectory $resultsPath `
            -TimeoutSeconds $TimeoutSeconds 2>&1
        $exitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorActionPreference
    }

    return [pscustomobject]@{
        ExitCode = $exitCode
        Output = (($output | ForEach-Object { $_.ToString() }) -join [Environment]::NewLine)
        ArgumentsPath = $argumentsPath
        PidPath = $pidPath
        ResultsPath = $resultsPath
    }
}

try {
    New-Item -ItemType Directory -Path (Join-Path $fakeProjectPath "Assets") -Force | Out-Null
    New-Item -ItemType Directory -Path $fakeEditorDirectory -Force | Out-Null

    $fakeEditorSource = @'
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

public static class FakeUnityEditor
{
    public static int Main(string[] args)
    {
        File.WriteAllLines(Environment.GetEnvironmentVariable("RPG_FAKE_UNITY_ARGUMENTS_PATH"), args);
        string mode = Environment.GetEnvironmentVariable("RPG_FAKE_UNITY_MODE");
        if (mode == "Hang")
        {
            ProcessStartInfo childInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"Start-Sleep -Seconds 300\"");
            childInfo.UseShellExecute = false;
            childInfo.CreateNoWindow = true;
            Process child = Process.Start(childInfo);
            File.WriteAllLines(
                Environment.GetEnvironmentVariable("RPG_FAKE_UNITY_PID_PATH"),
                new[] { Process.GetCurrentProcess().Id.ToString(), child.Id.ToString() });
            Thread.Sleep(Timeout.Infinite);
        }

        string platform = GetArgumentValue(args, "-testPlatform");
        string resultPath = GetArgumentValue(args, "-testResults");
        string logPath = GetArgumentValue(args, "-logFile");
        string expectedAssemblyName = platform == "EditMode" ? "Rpg.Tests.EditMode" : "Rpg.Tests.PlayMode";

        if (mode == "Delayed")
        {
            Thread.Sleep(300);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(resultPath));
        File.WriteAllText(logPath, mode == "FatalLog" ? "Scripts have compiler errors" : "Fake Unity completed");

        string xml;
        if (mode == "Foreign")
        {
            xml = "<test-run result=\"Passed\" total=\"1\" passed=\"1\" failed=\"0\" inconclusive=\"0\" skipped=\"0\"><test-suite type=\"Assembly\" name=\"Other.Tests.dll\" fullname=\"Other.Tests\" result=\"Passed\" total=\"1\" passed=\"1\" failed=\"0\" inconclusive=\"0\" skipped=\"0\" /></test-run>";
        }
        else if (mode == "Skipped")
        {
            xml = string.Format("<test-run result=\"Passed\" total=\"2\" passed=\"1\" failed=\"0\" inconclusive=\"0\" skipped=\"1\"><test-suite type=\"Assembly\" name=\"Other.Tests.dll\" fullname=\"Other.Tests\" result=\"Passed\" total=\"1\" passed=\"1\" failed=\"0\" inconclusive=\"0\" skipped=\"0\" /><test-suite type=\"Assembly\" name=\"{0}.dll\" fullname=\"{0}\" result=\"Passed\" total=\"1\" passed=\"0\" failed=\"0\" inconclusive=\"0\" skipped=\"1\" /></test-run>", expectedAssemblyName);
        }
        else
        {
            xml = string.Format("<test-run result=\"Passed\" total=\"1\" passed=\"1\" failed=\"0\" inconclusive=\"0\" skipped=\"0\"><test-suite type=\"Assembly\" name=\"{0}.dll\" fullname=\"{0}\" result=\"Passed\" total=\"1\" passed=\"1\" failed=\"0\" inconclusive=\"0\" skipped=\"0\" /></test-run>", expectedAssemblyName);
        }
        File.WriteAllText(resultPath, xml);
        return mode == "ExitNonzero" ? 7 : 0;
    }

    private static string GetArgumentValue(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length)
        {
            throw new ArgumentException("Missing fake Unity argument: " + name);
        }
        return args[index + 1];
    }
}
'@
    $compiler = New-Object Microsoft.CSharp.CSharpCodeProvider
    $compilerParameters = New-Object System.CodeDom.Compiler.CompilerParameters
    $compilerParameters.GenerateExecutable = $true
    $compilerParameters.GenerateInMemory = $false
    $compilerParameters.OutputAssembly = $fakeEditorPath
    [void]$compilerParameters.ReferencedAssemblies.Add("System.dll")
    try {
        $compilerResults = $compiler.CompileAssemblyFromSource($compilerParameters, [string[]]@($fakeEditorSource))
    }
    finally {
        $compiler.Dispose()
    }
    $compilerErrors = @($compilerResults.Errors | Where-Object { -not $_.IsWarning })
    if ($compilerErrors.Count -gt 0) {
        throw "Fake Unity editor compilation failed: $($compilerErrors -join [Environment]::NewLine)"
    }

    $editMode = Invoke-UnityWrapperCase -Name "Delayed EditMode" -Platform "EditMode" -Mode "Delayed"
    Assert-Equal 0 $editMode.ExitCode "A delayed valid EditMode result must pass. Output: $($editMode.Output)"
    $editModeArguments = @(Get-Content -LiteralPath $editMode.ArgumentsPath)
    $expectedEditModeArguments = @(
        "-batchmode",
        "-nographics",
        "-projectPath", $fakeProjectPath,
        "-runTests",
        "-testPlatform", "EditMode",
        "-assemblyNames", "Rpg.Tests.EditMode",
        "-testResults", (Join-Path $editMode.ResultsPath "EditMode-results.xml"),
        "-logFile", (Join-Path $editMode.ResultsPath "EditMode.log")
    )
    Assert-SequenceEqual $expectedEditModeArguments $editModeArguments "The executed EditMode Unity argument contract must match UTF 1.1.33."
    Assert-Equal $false ($editModeArguments -contains "-quit") "The executed Unity argument contract must not pass -quit to UTF 1.1.33."

    $playMode = Invoke-UnityWrapperCase -Name "Expected PlayMode" -Platform "PlayMode" -Mode "Expected"
    Assert-Equal 0 $playMode.ExitCode "A valid PlayMode result must pass. Output: $($playMode.Output)"
    $playModeArguments = @(Get-Content -LiteralPath $playMode.ArgumentsPath)
    Assert-Equal "Rpg.Tests.PlayMode" $playModeArguments[8] "PlayMode must execute with its dedicated assembly filter."

    $foreign = Invoke-UnityWrapperCase -Name "Foreign Assembly" -Platform "EditMode" -Mode "Foreign"
    Assert-Equal 19 $foreign.ExitCode "A passing foreign assembly must fail the expected assembly gate. Output: $($foreign.Output)"
    Assert-Contains "Rpg.Tests.EditMode" $foreign.Output "The foreign-assembly failure must identify the expected suite."

    $skipped = Invoke-UnityWrapperCase -Name "Skipped Expected Assembly" -Platform "EditMode" -Mode "Skipped"
    Assert-Equal 19 $skipped.ExitCode "An all-skipped expected assembly must fail even when another assembly passes. Output: $($skipped.Output)"

    $fatalLog = Invoke-UnityWrapperCase -Name "Fatal Log" -Platform "EditMode" -Mode "FatalLog"
    Assert-Equal 15 $fatalLog.ExitCode "Fatal Unity log content must fail before accepting XML. Output: $($fatalLog.Output)"

    $nonzero = Invoke-UnityWrapperCase -Name "Nonzero Editor Exit" -Platform "EditMode" -Mode "ExitNonzero"
    Assert-Equal 20 $nonzero.ExitCode "A nonzero Unity exit must fail even when valid XML exists. Output: $($nonzero.Output)"

    $timeout = Invoke-UnityWrapperCase -Name "Timeout" -Platform "EditMode" -Mode "Hang" -TimeoutSeconds 1
    Assert-Equal 21 $timeout.ExitCode "A hung Unity process must return the distinct timeout code. Output: $($timeout.Output)"
    Assert-Contains "process tree was terminated" $timeout.Output "The timeout failure must report process-tree termination."
    $hungProcessIds = @(Get-Content -LiteralPath $timeout.PidPath | ForEach-Object { [int]$_ })
    foreach ($hungProcessId in $hungProcessIds) {
        $stillRunning = Get-Process -Id $hungProcessId -ErrorAction SilentlyContinue
        Assert-Equal -Expected $null -Actual $stillRunning -Message "Timeout must terminate fake Unity process tree member $hungProcessId."
    }
}
finally {
    $env:RPG_FAKE_UNITY_MODE = $originalFakeMode
    $env:RPG_FAKE_UNITY_ARGUMENTS_PATH = $originalFakeArgumentsPath
    $env:RPG_FAKE_UNITY_PID_PATH = $originalFakePidPath
    if ($testRoot.StartsWith($allowedTestRoot, [System.StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $testRoot)) {
        $cleanupDeadline = [DateTime]::UtcNow.AddSeconds(5)
        while (Test-Path -LiteralPath $testRoot) {
            try {
                Remove-Item -LiteralPath $testRoot -Recurse -Force -ErrorAction Stop
            }
            catch {
                if ([DateTime]::UtcNow -ge $cleanupDeadline) {
                    throw
                }
                Start-Sleep -Milliseconds 100
            }
        }
    }
}

Write-Output "Unity test result parser checks passed."
