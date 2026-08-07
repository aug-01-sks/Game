function Get-ExpectedUnityTestAssemblyName {
    param(
        [Parameter(Mandatory = $true)]
        [ValidateSet("EditMode", "PlayMode")]
        [string]$Platform
    )

    if ($Platform -eq "EditMode") {
        return "Rpg.Tests.EditMode"
    }

    return "Rpg.Tests.PlayMode"
}

function ConvertTo-UnityTestResultSummary {
    param(
        [Parameter(Mandatory = $true)]
        $ResultNode,

        [Parameter(Mandatory = $true)]
        [bool]$LegacyFormat
    )

    if (-not $LegacyFormat) {
        return [pscustomobject]@{
            Total = [int]$ResultNode.GetAttribute("total")
            Passed = [int]$ResultNode.GetAttribute("passed")
            Failed = [int]$ResultNode.GetAttribute("failed")
            Inconclusive = [int]$ResultNode.GetAttribute("inconclusive")
            Skipped = [int]$ResultNode.GetAttribute("skipped")
            ResultAccepted = $ResultNode.GetAttribute("result") -eq "Passed"
        }
    }

    $total = [int]$ResultNode.GetAttribute("total")
    $failed = [int]$ResultNode.GetAttribute("failures") + [int]$ResultNode.GetAttribute("errors")
    $inconclusive = [int]$ResultNode.GetAttribute("inconclusive")
    $skipped = [int]$ResultNode.GetAttribute("not-run")
    return [pscustomobject]@{
        Total = $total
        Passed = [Math]::Max(0, $total - $failed - $skipped)
        Failed = $failed
        Inconclusive = $inconclusive
        Skipped = $skipped
        ResultAccepted = $failed -eq 0
    }
}

function Get-UnityTestResultSummary {
    param(
        [Parameter(Mandatory = $true)]
        [xml]$ResultXml
    )

    $testRun = $ResultXml.SelectSingleNode("/test-run")
    if ($null -ne $testRun) {
        return ConvertTo-UnityTestResultSummary -ResultNode $testRun -LegacyFormat $false
    }

    $legacyRun = $ResultXml.SelectSingleNode("/test-results")
    if ($null -ne $legacyRun) {
        return ConvertTo-UnityTestResultSummary -ResultNode $legacyRun -LegacyFormat $true
    }

    throw "Unsupported NUnit XML root."
}

function Get-UnityTestAssemblySummary {
    param(
        [Parameter(Mandatory = $true)]
        [xml]$ResultXml,

        [Parameter(Mandatory = $true)]
        [string]$ExpectedAssemblyName
    )

    $assemblySuite = $null
    foreach ($suite in @($ResultXml.SelectNodes("//test-suite[@type='Assembly']"))) {
        foreach ($identity in @($suite.GetAttribute("name"), $suite.GetAttribute("fullname"))) {
            if ([string]::IsNullOrWhiteSpace($identity)) {
                continue
            }

            $leafName = [System.IO.Path]::GetFileNameWithoutExtension($identity)
            if ($identity.Equals($ExpectedAssemblyName, [System.StringComparison]::OrdinalIgnoreCase) -or
                $leafName.Equals($ExpectedAssemblyName, [System.StringComparison]::OrdinalIgnoreCase)) {
                $assemblySuite = $suite
                break
            }
        }

        if ($null -ne $assemblySuite) {
            break
        }
    }

    if ($null -eq $assemblySuite) {
        throw "Expected Unity test assembly suite was not found: $ExpectedAssemblyName"
    }

    if ($null -ne $ResultXml.SelectSingleNode("/test-run")) {
        return ConvertTo-UnityTestResultSummary -ResultNode $assemblySuite -LegacyFormat $false
    }

    if ($null -ne $ResultXml.SelectSingleNode("/test-results")) {
        return ConvertTo-UnityTestResultSummary -ResultNode $assemblySuite -LegacyFormat $true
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
