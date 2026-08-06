function Get-UnityTestResultSummary {
    param(
        [Parameter(Mandatory = $true)]
        [xml]$ResultXml
    )

    $testRun = $ResultXml.SelectSingleNode("/test-run")
    if ($null -ne $testRun) {
        return [pscustomobject]@{
            Total = [int]$testRun.GetAttribute("total")
            Passed = [int]$testRun.GetAttribute("passed")
            Failed = [int]$testRun.GetAttribute("failed")
            Inconclusive = [int]$testRun.GetAttribute("inconclusive")
            Skipped = [int]$testRun.GetAttribute("skipped")
            ResultAccepted = $testRun.GetAttribute("result") -eq "Passed"
        }
    }

    $legacyRun = $ResultXml.SelectSingleNode("/test-results")
    if ($null -ne $legacyRun) {
        $total = [int]$legacyRun.GetAttribute("total")
        $failed = [int]$legacyRun.GetAttribute("failures") + [int]$legacyRun.GetAttribute("errors")
        $inconclusive = [int]$legacyRun.GetAttribute("inconclusive")
        $skipped = [int]$legacyRun.GetAttribute("not-run")
        return [pscustomobject]@{
            Total = $total
            Passed = [Math]::Max(0, $total - $failed - $skipped)
            Failed = $failed
            Inconclusive = $inconclusive
            Skipped = $skipped
            ResultAccepted = $failed -eq 0
        }
    }

    throw "Unsupported NUnit XML root."
}

function Test-UnityTestResultSummary {
    param(
        [Parameter(Mandatory = $true)]
        $Summary
    )

    return $Summary.ResultAccepted -and
           $Summary.Total -gt 0 -and
           $Summary.Passed -gt 0 -and
           $Summary.Failed -eq 0 -and
           $Summary.Inconclusive -eq 0
}
