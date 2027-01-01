$projectName = "PaymentCalculator"

# Packages stay within their current major version, so moving to a new target framework generation is a deliberate edit.
$outdatedArgs = @('--version-lock', 'Major')

$testProjectFolder = "./tests/$projectName.Test"

$wpfProjectFolder = "./src/$projectName.Wpf"

$blazorWasmProjectFolder = "./src/$projectName.BlazorWasm"
$blazorWasmReleaseFolder = "./artifacts/dist/release/blazorWasm/wwwroot"
$blazorWasmDirectoryProduction = "../void-type.github.io/payment-calculator"
