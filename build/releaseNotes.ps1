[CmdletBinding()]
param(
  # The version being released. Used for the compare link and to skip the tag of this release when it already exists.
  [string] $Version,
  [string] $OutputPath = './artifacts/release-notes.md',
  # Add the body of each commit under its subject.
  [switch] $IncludeBodies
)

$originalLocation = Get-Location
$projectRoot = "$PSScriptRoot/../"

try {
  Set-Location -Path $projectRoot

  $headSha = (git rev-parse HEAD).Trim()

  # The previous release is the newest release tag reachable from here. The tag of this version is skipped so a retried release still lists its changes.
  # Joining the pattern to the option keeps PowerShell on Linux from globbing v* into a file name like version.json.
  $describeArgs = @('describe', '--tags', '--abbrev=0', '--match=v*')
  if (-not [string]::IsNullOrWhiteSpace($Version)) {
    $describeArgs += @('--exclude', "v$Version")
  }
  $describeArgs += $headSha

  $previousTag = (git @describeArgs 2>$null)
  $previousTag = if ($LASTEXITCODE -eq 0) { "$previousTag".Trim() } else { $null }

  $range = if ($previousTag) { "$previousTag..$headSha" } else { $headSha }

  # Unit separator and record separator keep subjects and bodies apart without depending on what the messages contain.
  $format = '%h%x1f%s%x1f%b%x1e'
  $log = (git log $range --no-merges "--pretty=format:$format") -join "`n"

  $lines = foreach ($record in ($log -split [char]0x1e)) {
    $fields = $record.Trim("`n", "`r", ' ') -split [char]0x1f
    if ($fields.Count -lt 2) {
      continue
    }

    $hash = $fields[0]
    $subject = $fields[1]

    # Dependabot and commits that say so don't belong in the notes.
    if ($subject -match '^\[skip notes\]' -or $subject -match '^Bump .+ from .+ to .+') {
      continue
    }

    $line = "* $subject (``$hash``)"

    if ($IncludeBodies -and $fields.Count -ge 3 -and -not [string]::IsNullOrWhiteSpace($fields[2])) {
      $body = ($fields[2].Trim() -split "`n" | Where-Object { $_ -notmatch '^Co-authored-by:' } | ForEach-Object { "  $_" }) -join "`n"
      if (-not [string]::IsNullOrWhiteSpace($body)) {
        $line = "$line`n$body"
      }
    }

    $line
  }

  $notes = New-Object System.Collections.Generic.List[string]
  $notes.Add('## Changes')
  $notes.Add('')

  if ($lines) {
    $lines | ForEach-Object { $notes.Add($_) }
  } else {
    $notes.Add('No changes since the previous release.')
  }

  $repository = $env:GITHUB_REPOSITORY
  if ($previousTag -and $repository) {
    $to = if ([string]::IsNullOrWhiteSpace($Version)) { $headSha } else { "v$Version" }
    $notes.Add('')
    $notes.Add("**Full changelog**: https://github.com/$repository/compare/$previousTag...$to")
  }

  $outputFullPath = [System.IO.Path]::GetFullPath($OutputPath, (Get-Location).Path)
  New-Item -ItemType Directory -Path (Split-Path $outputFullPath) -Force | Out-Null
  [System.IO.File]::WriteAllText($outputFullPath, ($notes -join "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))

  Write-Host "Wrote release notes to $OutputPath"
} finally {
  Set-Location $originalLocation
}
