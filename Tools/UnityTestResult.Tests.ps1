$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "UnityTestResult.ps1")

function Assert-Equal {
    param($Expected, $Actual, [string]$Message)
    if ($Expected -ne $Actual) {
        throw "$Message Expected=$Expected Actual=$Actual"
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

Write-Output "Unity test result parser checks passed."
