<#
.SYNOPSIS
    Parses Visual Studio / dotnet test TRX or xUnit v2+ XML report files and generates a Story -> Test -> Outcome -> Finding (F-id) matrix.

.DESCRIPTION
    Reads [Trait("Story", "...")] and [Trait("Finding", "F-xxx")] metadata from TRX UnitTest definitions
    (supporting <Properties><Property> and <TestCategory><TestCategoryItem>) or xUnit XML <traits><trait>
    nodes (emitted by `dotnet test --report-xunit-xml` when xUnit v3 TRX omits traits) and outputs a Markdown traceability matrix.

.PARAMETER TrxPath
    One or more paths to .trx or .xunit.xml files produced by `dotnet test`.

.PARAMETER OutputPath
    Optional path to write the generated Markdown matrix. Always prints to stdout as well.

.EXAMPLE
    pwsh tests/Design/trx-story-matrix.ps1 -TrxPath tests/Design/sample.trx
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]]$TrxPath,

    [Parameter(Mandatory = $false)]
    [string]$OutputPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Select-NodesNs {
    param(
        [System.Xml.XmlNode]$Node,
        [string]$XPath,
        [System.Xml.XmlNamespaceManager]$NsMgr,
        [string]$Prefix
    )
    if ($Prefix) {
        return $Node.SelectNodes($XPath, $NsMgr)
    }
    return $Node.SelectNodes($XPath.Replace('t:', ''))
}

function Select-SingleNodeNs {
    param(
        [System.Xml.XmlNode]$Node,
        [string]$XPath,
        [System.Xml.XmlNamespaceManager]$NsMgr,
        [string]$Prefix
    )
    if ($Prefix) {
        return $Node.SelectSingleNode($XPath, $NsMgr)
    }
    return $Node.SelectSingleNode($XPath.Replace('t:', ''))
}

$rows = [System.Collections.Generic.List[object]]::new()
$totalResults = 0
$passedCount = 0
$failedCount = 0

foreach ($path in $TrxPath) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Report file not found: $path"
    }

    [xml]$doc = Get-Content -LiteralPath $path -Raw -Encoding UTF8

    if ($doc.DocumentElement.LocalName -eq 'assemblies') {
        $tests = $doc.SelectNodes('//test')
        foreach ($t in $tests) {
            $name = $t.GetAttribute('name')
            $rawResult = $t.GetAttribute('result')
            $outcome = switch ($rawResult) {
                'Pass' { 'Passed' }
                'Fail' { 'Failed' }
                'Skip' { 'Skipped' }
                default { $rawResult }
            }

            $totalResults++
            if ($outcome -eq 'Passed') { $passedCount++ }
            elseif ($outcome -eq 'Failed') { $failedCount++ }

            $stories = [System.Collections.Generic.List[string]]::new()
            $findings = [System.Collections.Generic.List[string]]::new()
            $traits = $t.SelectNodes('./traits/trait')
            foreach ($tr in $traits) {
                $k = $tr.GetAttribute('name').Trim()
                $v = $tr.GetAttribute('value').Trim()
                if ([string]::IsNullOrEmpty($v)) { continue }

                if ($k -ieq 'Story' -and -not $stories.Contains($v)) {
                    $stories.Add($v)
                }
                elseif ($k -ieq 'Finding' -and -not $findings.Contains($v)) {
                    $findings.Add($v)
                }
            }

            $storyList = if ($stories.Count -gt 0) { $stories } else { @('(No Story trait)') }
            $fIdText = if ($findings.Count -gt 0) { ($findings -join ', ') } else { '—' }

            foreach ($story in $storyList) {
                $rows.Add([PSCustomObject]@{
                    Story   = $story
                    Test    = $name
                    Outcome = $outcome
                    Finding = $fIdText
                })
            }
        }
        continue
    }

    $nsUri = $doc.DocumentElement.NamespaceURI
    $nsMgr = New-Object System.Xml.XmlNamespaceManager($doc.NameTable)
    $prefix = ''
    if (-not [string]::IsNullOrWhiteSpace($nsUri)) {
        $nsMgr.AddNamespace('t', $nsUri)
        $prefix = 't:'
    }

    $definitions = @{}
    $unitTests = Select-NodesNs -Node $doc -XPath '//t:TestDefinitions/t:UnitTest' -NsMgr $nsMgr -Prefix $prefix

    foreach ($ut in $unitTests) {
        $id = $ut.GetAttribute('id')
        $name = $ut.GetAttribute('name')

        $stories = [System.Collections.Generic.List[string]]::new()
        $findings = [System.Collections.Generic.List[string]]::new()

        $props = Select-NodesNs -Node $ut -XPath './/t:Properties/t:Property' -NsMgr $nsMgr -Prefix $prefix
        foreach ($p in $props) {
            $keyNode = Select-SingleNodeNs -Node $p -XPath 't:Key' -NsMgr $nsMgr -Prefix $prefix
            $valNode = Select-SingleNodeNs -Node $p -XPath 't:Value' -NsMgr $nsMgr -Prefix $prefix
            if ($null -eq $keyNode -or $null -eq $valNode) { continue }

            $k = $keyNode.InnerText.Trim()
            $v = $valNode.InnerText.Trim()
            if ([string]::IsNullOrEmpty($v)) { continue }

            if ($k -ieq 'Story' -and -not $stories.Contains($v)) {
                $stories.Add($v)
            }
            elseif ($k -ieq 'Finding' -and -not $findings.Contains($v)) {
                $findings.Add($v)
            }
        }

        $cats = Select-NodesNs -Node $ut -XPath './/t:TestCategory/t:TestCategoryItem' -NsMgr $nsMgr -Prefix $prefix
        foreach ($c in $cats) {
            $raw = $c.GetAttribute('TestCategory')
            if ([string]::IsNullOrWhiteSpace($raw)) { continue }
            if ($raw -match '^(?i)Story\s*[:=]\s*(.+)$') {
                $v = $Matches[1].Trim()
                if (-not $stories.Contains($v)) { $stories.Add($v) }
            }
            elseif ($raw -match '^(?i)Finding\s*[:=]\s*(.+)$') {
                $v = $Matches[1].Trim()
                if (-not $findings.Contains($v)) { $findings.Add($v) }
            }
        }

        $definitions[$id] = [PSCustomObject]@{
            Id       = $id
            Name     = $name
            Stories  = $stories
            Findings = $findings
        }
    }

    $results = Select-NodesNs -Node $doc -XPath '//t:Results/t:UnitTestResult' -NsMgr $nsMgr -Prefix $prefix
    foreach ($res in $results) {
        $testId = $res.GetAttribute('testId')
        $testName = $res.GetAttribute('testName')
        $outcome = $res.GetAttribute('outcome')

        $totalResults++
        if ($outcome -eq 'Passed') { $passedCount++ }
        elseif ($outcome -eq 'Failed') { $failedCount++ }

        $def = if ($definitions.ContainsKey($testId)) { $definitions[$testId] } else { $null }
        $displayTest = if ($null -ne $def -and -not [string]::IsNullOrWhiteSpace($def.Name)) { $def.Name } else { $testName }

        $storyList = if ($null -ne $def -and $def.Stories.Count -gt 0) { $def.Stories } else { @('(No Story trait)') }
        $fIdText = if ($null -ne $def -and $def.Findings.Count -gt 0) { ($def.Findings -join ', ') } else { '—' }

        foreach ($story in $storyList) {
            $rows.Add([PSCustomObject]@{
                Story   = $story
                Test    = $displayTest
                Outcome = $outcome
                Finding = $fIdText
            })
        }
    }
}

$sortedRows = $rows | Sort-Object @{ Expression = { $_.Story -eq '(No Story trait)' } }, Story, Test

$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine('# Story -> Test -> Result -> Finding Matrix')
[void]$sb.AppendLine()
[void]$sb.AppendLine("Source TRX: ``$($TrxPath -join ', ')``")
[void]$sb.AppendLine()
[void]$sb.AppendLine('| Story | Test | Kết quả | F-id |')
[void]$sb.AppendLine('| --- | --- | --- | --- |')

foreach ($r in $sortedRows) {
    $sEsc = $r.Story.Replace('|', '\|')
    $tEsc = $r.Test.Replace('|', '\|')
    $oEsc = $r.Outcome.Replace('|', '\|')
    $fEsc = $r.Finding.Replace('|', '\|')
    [void]$sb.AppendLine("| $sEsc | ``$tEsc`` | $oEsc | $fEsc |")
}

$distinctStories = @($rows | Where-Object { $_.Story -ne '(No Story trait)' } | Select-Object -ExpandProperty Story -Unique).Count
$distinctFindings = @(
    $rows |
    Where-Object { $_.Finding -ne '—' } |
    ForEach-Object { $_.Finding -split ',\s*' } |
    Select-Object -Unique
).Count

[void]$sb.AppendLine()
[void]$sb.AppendLine("## Summary")
[void]$sb.AppendLine()
[void]$sb.AppendLine("- Total test results: **$totalResults** (Passed: **$passedCount**, Failed: **$failedCount**)")
[void]$sb.AppendLine("- Distinct stories covered: **$distinctStories**")
[void]$sb.AppendLine("- Distinct findings linked: **$distinctFindings**")

$markdown = $sb.ToString()

if (-not [string]::IsNullOrWhiteSpace($OutputPath)) {
    $parentDir = Split-Path -Parent $OutputPath
    if (-not [string]::IsNullOrWhiteSpace($parentDir) -and -not (Test-Path -LiteralPath $parentDir)) {
        New-Item -ItemType Directory -Path $parentDir -Force | Out-Null
    }
    Set-Content -LiteralPath $OutputPath -Value $markdown -Encoding UTF8
}

Write-Output $markdown
