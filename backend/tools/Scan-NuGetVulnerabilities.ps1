<#
.SYNOPSIS
  Fails when a direct or transitive NuGet package has a Critical or High advisory that is not risk-accepted.

.DESCRIPTION
  Runs `dotnet list <solution> package --vulnerable --include-transitive` and inspects its JSON report.
  The solution must be restored beforehand. Accepted risks are read from the acceptances file; an
  acceptance applies to one package and one advisory URL, and stops applying after its expiry date.
#>
[CmdletBinding()]
param(
  [string]$Solution,
  [string]$AcceptancesPath,
  [string[]]$FailOn = @('Critical', 'High')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$backendRoot = Split-Path $PSScriptRoot -Parent
if (-not $Solution) { $Solution = Join-Path $backendRoot 'Krakenar.slnx' }
if (-not $AcceptancesPath) { $AcceptancesPath = Join-Path $backendRoot 'vulnerability-acceptances.json' }

function Get-OptionalProperty($Object, [string]$Name) {
  if ($null -ne $Object -and $Object.PSObject.Properties.Name -contains $Name) { return $Object.$Name }
  return $null
}

$today = (Get-Date).Date
$failures = New-Object System.Collections.Generic.List[string]

$acceptances = @()
if (Test-Path $AcceptancesPath) {
  $acceptances = @(Get-OptionalProperty (Get-Content $AcceptancesPath -Raw | ConvertFrom-Json) 'acceptances')
}
foreach ($acceptance in $acceptances) {
  foreach ($field in 'package', 'advisoryUrl', 'severity', 'owner', 'acceptedOn', 'expiresOn', 'reason') {
    if ([string]::IsNullOrWhiteSpace([string](Get-OptionalProperty $acceptance $field))) {
      $failures.Add("Risk acceptance for '$(Get-OptionalProperty $acceptance 'package')' is missing '$field'.")
    }
  }
}

& dotnet list $Solution package --vulnerable --include-transitive
if ($LASTEXITCODE -ne 0) { throw "dotnet list package --vulnerable failed with exit code $LASTEXITCODE." }

$json = & dotnet list $Solution package --vulnerable --include-transitive --format json --output-version 1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "dotnet list package --vulnerable --format json failed with exit code $LASTEXITCODE." }
$report = $json | ConvertFrom-Json

foreach ($problem in @(Get-OptionalProperty $report 'problems')) {
  if ($null -ne $problem) {
    $failures.Add("Scan problem ($(Get-OptionalProperty $problem 'level')): $(Get-OptionalProperty $problem 'project') $(Get-OptionalProperty $problem 'text')")
  }
}

$findings = @{}
foreach ($project in @(Get-OptionalProperty $report 'projects')) {
  foreach ($framework in @(Get-OptionalProperty $project 'frameworks')) {
    $packages = @(Get-OptionalProperty $framework 'topLevelPackages') + @(Get-OptionalProperty $framework 'transitivePackages')
    foreach ($package in $packages) {
      foreach ($vulnerability in @(Get-OptionalProperty $package 'vulnerabilities')) {
        if ($null -eq $vulnerability -or $FailOn -notcontains $vulnerability.severity) { continue }
        $key = "$($package.id)|$($package.resolvedVersion)|$($vulnerability.advisoryurl)"
        if (-not $findings.ContainsKey($key)) {
          $findings[$key] = [pscustomobject]@{
            Package     = $package.id
            Version     = $package.resolvedVersion
            Severity    = $vulnerability.severity
            AdvisoryUrl = $vulnerability.advisoryurl
            Projects    = New-Object System.Collections.Generic.List[string]
          }
        }
        $findings[$key].Projects.Add((Split-Path $project.path -Leaf))
      }
    }
  }
}

foreach ($finding in $findings.Values | Sort-Object Package, Version, AdvisoryUrl) {
  $acceptance = $acceptances | Where-Object {
    $_.package -eq $finding.Package -and $_.advisoryUrl -eq $finding.AdvisoryUrl
  } | Select-Object -First 1
  $label = "$($finding.Severity) $($finding.Package) $($finding.Version) $($finding.AdvisoryUrl) ($(@($finding.Projects | Sort-Object -Unique) -join ', '))"

  if ($null -eq $acceptance) {
    $failures.Add("Unaccepted vulnerability: $label")
  }
  elseif ([datetime]::Parse($acceptance.expiresOn).Date -lt $today) {
    $failures.Add("Expired risk acceptance ($($acceptance.expiresOn), owner $($acceptance.owner)): $label")
  }
  else {
    Write-Host "Risk accepted by $($acceptance.owner) on $($acceptance.acceptedOn) until $($acceptance.expiresOn): $label"
  }
}

if ($failures.Count -gt 0) {
  $failures | ForEach-Object { Write-Host "::error::$_" }
  Write-Host "NuGet vulnerability gate failed: $($failures.Count) issue(s) at severity $($FailOn -join '/')."
  exit 1
}

Write-Host "NuGet vulnerability gate passed: no unaccepted $($FailOn -join '/') findings in direct or transitive packages."
