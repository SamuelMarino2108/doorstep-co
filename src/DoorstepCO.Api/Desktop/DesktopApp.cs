using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace DoorstepCO.Api.Desktop;

/// <summary>
/// Runs the API as an app that a person opens with a double click: only this computer can reach it, the verified
/// addresses are on, and the web UI opens in the browser. Builds with <c>-p:DesktopApp=true</c> turn it on.
/// </summary>
internal static class DesktopApp
{
    public const int DefaultPort = 5132;

    private const string EnabledSwitch = "DoorstepCO.DesktopApp";
    private const string FeaturesPath = "/features";
    private const string FeaturesMarker = "verifiedAddresses";

    private static readonly TimeSpan _probeTimeout = TimeSpan.FromSeconds(3);

    public static bool IsEnabled => AppContext.TryGetSwitch(EnabledSwitch, out var enabled) && enabled;

    public static string UrlFor(int port) => $"http://{IPAddress.Loopback}:{port}";

    /// <summary>
    /// Returns the preferred port or, when another program uses it, a free one.
    /// </summary>
    public static int FindPort(int preferredPort) =>
        TryBind(preferredPort) ?? TryBind(0) ?? throw new InvalidOperationException("There is no free port.");

    /// <summary>
    /// Tells whether Doorstep CO already answers at the address.
    /// </summary>
    public static async Task<bool> IsRunningAsync(string url)
    {
        // A company proxy must not get the requests to this computer.
        using var handler = new HttpClientHandler { UseProxy = false };
        using var client = new HttpClient(handler) { Timeout = _probeTimeout };
        try
        {
            var features = await client.GetStringAsync(new Uri(url + FeaturesPath));
            return features.Contains(FeaturesMarker, StringComparison.Ordinal);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    public static void Configure(WebApplicationBuilder builder, string url)
    {
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AllowedHosts"] = $"localhost;{IPAddress.Loopback}",
            ["VerifiedAddresses:Enabled"] = bool.TrueString,
            ["Logging:LogLevel:Default"] = nameof(LogLevel.Warning),
        });
        builder.WebHost.UseUrls(url);
    }

    public static void OpenBrowser(string url)
    {
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            // Without a default browser, the window still shows the address to copy.
        }
    }

    private static int? TryBind(int port)
    {
        using var listener = new TcpListener(IPAddress.Loopback, port);
        try
        {
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        catch (SocketException)
        {
            return null;
        }
    }
}
