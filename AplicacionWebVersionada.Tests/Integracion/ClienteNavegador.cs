using System.Net;
using System.Text.RegularExpressions;

namespace AplicacionWebVersionada.Tests.Integracion;

/// <summary>
/// Envuelve un <see cref="HttpClient"/> para usar la aplicación como un navegador:
/// lee el token antifalsificación del formulario antes de cada POST.
/// </summary>
public sealed partial class ClienteNavegador(HttpClient http) : IDisposable
{
    public const string PasswordPrueba = "Prueba#2026a";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public HttpClient Http => http;

    public Task<HttpResponseMessage> GetAsync(string url) => http.GetAsync(new Uri(url, UriKind.Relative), Ct);

    public async Task<string> GetHtmlAsync(string url)
    {
        using var respuesta = await GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync(Ct));
    }

    /// <summary>Abre <paramref name="urlFormulario"/>, toma su token y envía el formulario a <paramref name="urlEnvio"/>.</summary>
    public async Task<HttpResponseMessage> EnviarFormularioAsync(string urlFormulario, string urlEnvio, Dictionary<string, string> campos)
    {
        var html = await GetHtmlAsync(urlFormulario);
        var token = TokenAntifalsificacion().Match(html);
        Assert.True(token.Success, $"No hay token antifalsificación en {urlFormulario}.");

        using var contenido = new FormUrlEncodedContent(campos.Append(new("__RequestVerificationToken", token.Groups[1].Value)));
        return await http.PostAsync(new Uri(urlEnvio, UriKind.Relative), contenido, Ct);
    }

    public async Task RegistrarAsync(string email)
    {
        using var respuesta = await EnviarFormularioAsync("/Cuenta/Registro", "/Cuenta/Registro", new()
        {
            ["Email"] = email,
            ["Password"] = PasswordPrueba,
            ["ConfirmarPassword"] = PasswordPrueba,
        });
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
    }

    /// <summary>Crea un documento y devuelve su identificador, leído de la redirección.</summary>
    public async Task<int> CrearDocumentoAsync(string titulo, string contenido)
    {
        using var respuesta = await EnviarFormularioAsync("/Documentos/Crear", "/Documentos/Crear", new()
        {
            ["Titulo"] = titulo,
            ["Contenido"] = contenido,
        });
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var ubicacion = respuesta.Headers.Location!.OriginalString;
        return int.Parse(ubicacion[(ubicacion.LastIndexOf('/') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
    }

    public void Dispose() => http.Dispose();

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenAntifalsificacion();
}
