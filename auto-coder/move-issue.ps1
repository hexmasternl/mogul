<#
.SYNOPSIS
  Moves an issue to a lane (Status) of the Mogul GitHub project and prints one status line.

.EXAMPLE
  pwsh -NoProfile -File auto-coder/move-issue.ps1 -Issue 12 -Status "In progress"
#>
param(
    [Parameter(Mandatory)] [int]    $Issue,
    [Parameter(Mandatory)] [string] $Status,
    [string] $Owner         = 'hexmasternl',
    [int]    $ProjectNumber = 6,
    [string] $Repo          = 'hexmasternl/mogul'
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

function Invoke-Gh {
    $out = & gh @args 2>&1
    if ($LASTEXITCODE -ne 0) { throw "gh $($args -join ' ') failed: $out" }
    return ($out -join "`n")
}

$project = Invoke-Gh project view $ProjectNumber --owner $Owner --format json | ConvertFrom-Json
$fields  = (Invoke-Gh project field-list $ProjectNumber --owner $Owner --format json | ConvertFrom-Json).fields
$field   = $fields | Where-Object { $_.name -eq 'Status' } | Select-Object -First 1
if (-not $field) { throw "Project #$ProjectNumber has no Status field." }

$option = $field.options | Where-Object { $_.name -ieq $Status.Trim() } | Select-Object -First 1
if (-not $option) {
    throw "Unknown lane '$Status'. Lanes: $(($field.options.name) -join ', ')"
}

$items = (Invoke-Gh project item-list $ProjectNumber --owner $Owner --format json --limit 1000 | ConvertFrom-Json).items
$item  = $items | Where-Object {
    $_.content.type -eq 'Issue' -and $_.content.number -eq $Issue -and
    ($_.content.repository -eq $Repo -or $_.content.url -like "*github.com/$Repo/issues/*")
} | Select-Object -First 1
if (-not $item) { throw "Issue #$Issue is not on project #$ProjectNumber." }

$from = if ($item.status) { $item.status } else { '(none)' }
if ($from -ieq $option.name) {
    Write-Output "[autocoder] LANE    #$Issue already in '$($option.name)'"
    exit 0
}

Invoke-Gh project item-edit --id $item.id --project-id $project.id --field-id $field.id `
    --single-select-option-id $option.id | Out-Null

Write-Output "[autocoder] LANE    #$Issue '$($item.content.title)': $from -> $($option.name)"
