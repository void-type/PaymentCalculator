# Builds the Blazor WASM app and copies it into the sibling void-type.github.io repo.
# Review and commit the changes in that repo to release.
[CmdletBinding()]
param(
  [switch] $SkipFormat,
  [switch] $SkipOutdated,
  [switch] $SkipTest
)

$originalLocation = Get-Location
$projectRoot = "$PSScriptRoot/../"

try {
  Set-Location -Path $projectRoot
  . ./build/buildSettings.ps1

  if (-not (Test-Path -Path $blazorWasmDirectoryProduction)) {
    throw "No GitHub Pages checkout found at $blazorWasmDirectoryProduction"
  }

  & ./build/build.ps1 -Configuration 'Release' -SkipFormat:$SkipFormat -SkipOutdated:$SkipOutdated -SkipTest:$SkipTest -SkipTestReport
  if ($LASTEXITCODE -ne 0) {
    throw 'Build failed, nothing was deployed.'
  }

  & ./build/deployBlazorWasmToProduction.ps1

  $pagesRepo = Resolve-Path "$blazorWasmDirectoryProduction/.."
  Write-Host "`nChanges staged for release in ${pagesRepo}:"
  git -C $pagesRepo status --short
} finally {
  Set-Location $originalLocation
}
