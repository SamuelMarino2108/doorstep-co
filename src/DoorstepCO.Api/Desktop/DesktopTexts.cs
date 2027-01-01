namespace DoorstepCO.Api.Desktop;

/// <summary>
/// Texts of the desktop app's window. They are in Spanish, like the web UI.
/// </summary>
internal static class DesktopTexts
{
    public const string Title = "Doorstep CO";

    public const string Starting = "Abriendo Doorstep CO. La primera vez puede tardar un poco...";

    public const string AlreadyRunning = "Doorstep CO ya estaba abierto. Se abre de nuevo la página.";

    public static string Running(string url) => $"""

        Doorstep CO está abierto en {url}
        Si la página no se abre sola, copia esa dirección en el navegador.

        Deja esta ventana abierta mientras lo usas. Para cerrar Doorstep CO, cierra esta ventana.
        """;
}
