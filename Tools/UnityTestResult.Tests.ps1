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

function Assert-Matches {
    param([string]$Pattern, [string]$Actual, [string]$Message)
    if (-not [regex]::IsMatch($Actual, $Pattern)) {
        throw "$Message Pattern=$Pattern"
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

$invokeUnityTestsText = Get-Content -LiteralPath (Join-Path $PSScriptRoot "Invoke-UnityTests.ps1") -Raw
Assert-Equal $false ($invokeUnityTestsText.Contains('"-quit"')) "The Unity test wrapper must not pass -quit to UTF 1.1.33."
Assert-Matches '"-assemblyNames"\s*,\s*\$expectedAssemblyName' $invokeUnityTestsText "The Unity test wrapper must pass the expected assembly filter."
Assert-Matches 'Get-ExpectedUnityTestAssemblyName\s+-Platform\s+\$Platform' $invokeUnityTestsText "The Unity test wrapper must derive the assembly from the selected platform."
Assert-Matches 'Get-UnityTestAssemblySummary\s+\$resultXml\s+\$expectedAssemblyName' $invokeUnityTestsText "The Unity test wrapper must validate the expected assembly suite in XML."

Write-Output "Unity test result parser checks passed."
