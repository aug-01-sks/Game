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
        return [pscustomobject]@{
            Total = [int]$assemblySuite.GetAttribute("total")
            Passed = [int]$assemblySuite.GetAttribute("passed")
            Failed = [int]$assemblySuite.GetAttribute("failed")
            Inconclusive = [int]$assemblySuite.GetAttribute("inconclusive")
            Skipped = [int]$assemblySuite.GetAttribute("skipped")
            ResultAccepted = $assemblySuite.GetAttribute("result") -eq "Passed"
        }
    }

    if ($null -ne $ResultXml.SelectSingleNode("/test-results")) {
        $total = [int]$assemblySuite.GetAttribute("total")
        $failed = [int]$assemblySuite.GetAttribute("failures") + [int]$assemblySuite.GetAttribute("errors")
        $inconclusive = [int]$assemblySuite.GetAttribute("inconclusive")
        $skipped = [int]$assemblySuite.GetAttribute("not-run")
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
