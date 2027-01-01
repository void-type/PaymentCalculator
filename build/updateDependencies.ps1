$originalLocation = Get-Location
$projectRoot = "$PSScriptRoot/../"

try {
  Set-Location -Path $projectRoot
  . ./build/buildSettings.ps1

  # Tools stay within their current major version like the packages do.
  $tools = (Get-Content -Path './.config/dotnet-tools.json' -Raw | ConvertFrom-Json).tools

  foreach ($tool in $tools.PSObject.Properties) {
    $currentMajor = $tool.Value.version.Split('.')[0]
    dotnet tool update --local $tool.Name --version "$currentMajor.*"
  }

  # Known vulnerabilities fail restore (see Directory.Build.props), which would stop dotnet outdated from updating anything.
  # Report them as warnings during the update, then check for them again below.
  $env:NuGetAuditWarnAsError = 'false'

  try {
    dotnet outdated @outdatedArgs -u

    if ($LASTEXITCODE -ne 0) {
      Write-Warning "Some packages could not be updated automatically. Update them by hand in Directory.Packages.props."
      dotnet outdated @outdatedArgs
    }
  } finally {
    Remove-Item -Path Env:\NuGetAuditWarnAsError -ErrorAction SilentlyContinue
  }

  dotnet restore --force-evaluate
  if ($LASTEXITCODE -ne 0) {
    Write-Warning "Known vulnerabilities remain. Find the vulnerable package in the restore output above, then run 'dotnet nuget why <project> <package>' to see what brings it in. If no newer version of that parent fixes it, pin a patched version in Directory.Packages.props and reference it from the project that needs it."
  }

} finally {
  Set-Location -Path $originalLocation
}
