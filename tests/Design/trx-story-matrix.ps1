<#
.SYNOPSIS
    Parses a Visual Studio / dotnet test TRX file and generates a Story -> Test -> Outcome -> Finding (F-id) matrix.

.DESCRIPTION
    Reads [Trait("Story", "...")] and [Trait("Finding", "F-xxx")] metadata from TRX UnitTest definitions
    (supporting both <Properties><Property> and <TestCategory><TestCategoryItem> formats) and joins them
    with <UnitTestResult> outcomes to output a Markdown traceability matrix.

.PARAMETER TrxPath
    Path to the .trx file produced by `dotnet test --logger trx`.

.PARAMETER OutputPath
    Optional path to write the generated Markdown matrix. Always prints to stdout as well.

.EXAMPLE
    pwsh tests/Design/trx-story-matrix.ps1 -TrxPath tests/Design/sample.trx
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$TrxPath,

    [Parameter(Mandatory = $false)]
    [string]$OutputPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $TrxPath)) {
    throw "TRX file not found: $TrxPath"
}

[xml]$doc = Get-Content -LiteralPath $TrxPath -Raw -Encoding UTF8

$nsUri = $doc.DocumentElement.NamespaceURI
$nsMgr = New-Object System.Xml.XmlNamespaceManager($doc.NameTable)
$prefix = ''
if (-not [string]::IsNullOrWhiteSpace($nsUri)) {
    $nsMgr.AddNamespace('t', $nsUri)
    $prefix = 't:'
}

function Select-NodesNs {
    param([System.Xml.XmlNode]$Node, [string]$XPath)
    if ($prefix) {
        return $Node.SelectNodes($XPath, $nsMgr)
    }
    return $Node.SelectNodes($XPath.Replace('t:', ''))
}

function Select-SingleNodeNs {
    param([System.Xml.XmlNode]$Node, [string]$XPath)
    if ($prefix) {
        return $Node.SelectSingleNode($XPath, $nsMgr)
    }
    return $Node.SelectSingleNode($XPath.Replace('t:', ''))
}

# 1. Index UnitTest definitions by id -> { Name, Stories, Findings }
$definitions = @{}
$unitTests = Select-NodesNs -Node $doc -XPath '//t:TestDefinitions/t:UnitTest'

foreach ($ut in $unitTests) {
    $id = $ut.GetAttribute('id')
    $name = $ut.GetAttribute('name')

    $stories = [System.Collections.Generic.List[string]]::new()
    $findings = [System.Collections.Generic.List[string]]::new()

    # Format A: <Properties><Property><Key>Story</Key><Value>ACC-1</Value></Property></Properties>
    $props = Select-NodesNs -Node $ut -XPath './/t:Properties/t:Property'
    foreach ($p in $props) {
        $keyNode = Select-SingleNodeNs -Node $p -XPath 't:Key'
        $valNode = Select-SingleNodeNs -Node $p -XPath 't:Value'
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

    # Format B: <TestCategory><TestCategoryItem TestCategory="Story=ACC-1" /></TestCategory>
    $cats = Select-NodesNs -Node $ut -XPath './/t:TestCategory/t:TestCategoryItem'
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

# 2. Join with UnitTestResult
$rows = [System.Collections.Generic.List[object]]::new()
$results = Select-NodesNs -Node $doc -XPath '//t:Results/t:UnitTestResult'

foreach ($res in $results) {
    $testId = $res.GetAttribute('testId')
    $testName = $res.GetAttribute('testName')
    $outcome = $res.GetAttribute('outcome')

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

# Sort: real stories alphabetically, "(No Story trait)" last
$sortedRows = $rows | Sort-Object @{ Expression = { $_.Story -eq '(No Story trait)' } }, Story, Test

# 3. Render Markdown
$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine('# Story -> Test -> Result -> Finding Matrix')
[void]$sb.AppendLine()
[void]$sb.AppendLine("Source TRX: ``$TrxPath``")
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

$totalResults = @($results).Count
$passedCount = @($results | Where-Object { $_.GetAttribute('outcome') -eq 'Passed' }).Count
$failedCount = @($results | Where-Object { $_.GetAttribute('outcome') -eq 'Failed' }).Count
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
