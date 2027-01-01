$originalLocation = Get-Location
$projectRoot = "$PSScriptRoot/../"

try {
  Set-Location -Path $projectRoot
  . ./build/buildSettings.ps1

  # Work around dotnet watch crashing on NBGV's shared PrivateP2PCaching.proj (dotnet/sdk#54552).
  $originalCacheMode = $env:NBGV_CacheMode
  $env:NBGV_CacheMode = 'None'

  dotnet watch --project "$blazorWasmProjectFolder" --configuration 'Debug'

} finally {
  # Don't leave caching off for later builds in this shell.
  $env:NBGV_CacheMode = $originalCacheMode
  Set-Location $originalLocation
}
