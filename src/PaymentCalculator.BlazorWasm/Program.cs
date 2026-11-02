using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace PaymentCalculator.BlazorWasm;

public static class Program
{
    public static Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        return builder.Build().RunAsync();
    }
}
