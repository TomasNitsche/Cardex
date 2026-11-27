<#
.SYNOPSIS
  Shows which changes since the last documentation synchronisation may have changed user-visible behaviour,
  so that forgotten documentation can be caught up with the next change. It informs; it never fails.

.DESCRIPTION
  Reads the baseline from docs/documentation-sync.md ("Last synchronised commit: <hash>" or "none"),
  lists the committed and uncommitted changes since then in the folders that carry behaviour
  (screens, application rules, domain, integrations, database) and says which documents they may affect.
  See AI/Skills/documentation-upkeep.md, section 6c.

.PARAMETER Since
  Compare with this commit instead of the baseline in docs/documentation-sync.md.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts\Check-DocumentationDrift.ps1
#>
param([string]$Since)

# git writes to stderr when there is no commit yet; that is not an error for this informational script.
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

# ── baseline ────────────────────────────────────────────────
$syncFile = Join-Path $root 'docs\documentation-sync.md'
if (-not $Since) {
    $text = if (Test-Path $syncFile) { Get-Content $syncFile -Raw } else { '' }
    $m = [regex]::Match($text, 'Last synchronised commit:\s*`?([0-9a-fA-F]{7,40}|none)`?')
    $Since = if ($m.Success) { $m.Groups[1].Value } else { 'none' }
}

$hasCommits = $true
$null = cmd /c "git rev-parse --verify --quiet HEAD >nul 2>nul"
if ($LASTEXITCODE -ne 0) { $hasCommits = $false }

# ── changed files ───────────────────────────────────────────
$files = New-Object System.Collections.Generic.HashSet[string]
if ($hasCommits) {
    if ($Since -eq 'none') {
        git ls-files | ForEach-Object { [void]$files.Add($_) }
    } else {
        git diff --name-only "$Since..HEAD" | ForEach-Object { [void]$files.Add($_) }
    }
}
git status --porcelain --untracked-files=all | ForEach-Object { [void]$files.Add(($_.Substring(3) -replace '"', '')) }
$files = @($files | ForEach-Object { $_ -replace '\\', '/' } | Sort-Object)

# area -> what may be affected
$areas = @(
    @{ Name = 'Screens, labels, menu (UI)';          Pattern = '^src/Cardex\.Web/(Components|wwwroot/cardex\.css)'; Docs = 'docs/business/process-*.md, statuses.md, docs/help/<role>.md, screenshot catalogue (+ screenshot task if a picture is outdated)' },
    @{ Name = 'Rules, statuses, workflow';           Pattern = '^src/Cardex\.Application/(Services|RequestWorkflow|RequestProgress|RequestChanges|CardRequestValidator|CardTypeCatalog|Mappings|DTOs)'; Docs = 'docs/business/process-*.md, statuses.md, help files' },
    @{ Name = 'Roles and permissions';               Pattern = '^src/Cardex\.Application/(RolePermissions|Services/RequestAccessService|Services/UserAdminService)'; Docs = 'docs/business/roles.md, administration.md, help files, PERMISSIONS.md' },
    @{ Name = 'Domain (entities, enums)';            Pattern = '^src/Cardex\.Domain/'; Docs = 'docs/business/statuses.md, roles.md, process-*.md' },
    @{ Name = 'Integrations (mail, directory, club registry)';  Pattern = '^src/Cardex\.Infrastructure/Integrations/'; Docs = 'docs/business/not-yet-implemented.md, statuses.md (notifications)' },
    @{ Name = 'Database';                            Pattern = '^src/Cardex\.Infrastructure/Persistence/Migrations/.*\.cs$'; Docs = 'usually none; docs only if behaviour changed' },
    @{ Name = 'API';                                 Pattern = '^src/Cardex\.Api/Controllers/'; Docs = 'usually none; docs only if behaviour changed' }
)

Write-Host ''
Write-Host "Documentation drift check" -ForegroundColor Cyan
Write-Host ("  baseline (docs/documentation-sync.md): {0}" -f $Since)
if (-not $hasCommits) { Write-Host '  the repository has no commits yet - listing the working tree' -ForegroundColor DarkGray }

$found = $false
foreach ($a in $areas) {
    $hit = @($files | Where-Object { $_ -match $a.Pattern })
    if ($hit.Count -eq 0) { continue }
    $found = $true
    Write-Host ''
    Write-Host ("{0}  ({1} file(s))" -f $a.Name, $hit.Count) -ForegroundColor Yellow
    Write-Host ("  may affect: {0}" -f $a.Docs) -ForegroundColor DarkGray
    $hit | Select-Object -First 12 | ForEach-Object { Write-Host "    $_" }
    if ($hit.Count -gt 12) { Write-Host ("    ... and {0} more" -f ($hit.Count - 12)) }
}

# ── were the documents touched since the baseline? ─────────
$docsTouched = @($files | Where-Object { $_ -like 'docs/*' })
Write-Host ''
if (-not $found) {
    Write-Host 'No behaviour-carrying files changed since the baseline - nothing to catch up.' -ForegroundColor Green
} elseif ($docsTouched.Count -gt 0) {
    Write-Host ("docs/ changed too ({0} file(s)). Check that they cover the changes above." -f $docsTouched.Count) -ForegroundColor Green
} else {
    Write-Host 'Behaviour-carrying files changed and docs/ did not. Review the changes above against docs/ (skill section 6c) and catch the documentation up.' -ForegroundColor Magenta
}
Write-Host ''
Write-Host 'After the documentation is brought up to date, set "Last synchronised commit" in docs/documentation-sync.md.' -ForegroundColor DarkGray
Write-Host ''
exit 0
