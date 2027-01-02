using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace PaymentCalculator.BlazorWasm.Shared;

/// <summary>
/// Lets the user pick the System, Light or Dark theme. wwwroot/js/theme.js stores and applies the choice.
/// </summary>
public partial class ThemeToggle : ComponentBase
{
    private static readonly (string Value, string Label)[] _options =
    [
        ("system", "System"),
        ("light", "Light"),
        ("dark", "Dark"),
    ];

    private string _preference = "system";

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;

    // theme.js has already applied the saved choice. WebAssembly can call it synchronously,
    // so the buttons render with the right one highlighted from the start.
    protected override void OnInitialized()
    {
        _preference = ((IJSInProcessRuntime)JsRuntime).Invoke<string>("appTheme.getPreference");
    }

    private async Task SetPreferenceAsync(string preference)
    {
        _preference = preference;
        await JsRuntime.InvokeVoidAsync("appTheme.setPreference", preference);
    }
}
