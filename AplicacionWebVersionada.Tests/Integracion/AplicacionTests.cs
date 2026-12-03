using System.Net;

namespace AplicacionWebVersionada.Tests.Integracion;

/// <summary>
/// Pruebas de extremo a extremo sobre HTTP: rutas, autenticación, permisos, CSRF y el flujo de versiones.
/// Todas comparten una instancia de la aplicación; cada prueba usa usuarios propios.
/// </summary>
public class AplicacionTests(AplicacionFactory factory) : IClassFixture<AplicacionFactory>
{
    private static string CorreoNuevo() => $"{Guid.NewGuid():N}@prueba.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Inicio_RespondeEnEspanol()
    {
        using var navegador = factory.CrearNavegador();

        var html = await navegador.GetHtmlAsync("/");

        Assert.Contains("<html lang=\"es\">", html, StringComparison.Ordinal);
        Assert.Contains("Aplicación Web Versionada", html, StringComparison.Ordinal);
        Assert.Contains($"v{Infraestructura.VersionAplicacion.Actual}</span>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RutaInexistente_DevuelvePagina404Propia()
    {
        using var navegador = factory.CrearNavegador();

        using var respuesta = await navegador.GetAsync("/no/existe");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("Página no encontrada", WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync(Ct)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/Documentos")]
    [InlineData("/Documentos/Crear")]
    [InlineData("/Documentos/Historial/1")]
    public async Task SinSesion_RedirigeAlLogin(string url)
    {
        using var navegador = factory.CrearNavegador();

        using var respuesta = await navegador.GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.StartsWith("/Cuenta/Login", respuesta.Headers.Location!.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Registro_ContrasenaDebil_MuestraLosErroresEnEspanol()
    {
        using var navegador = factory.CrearNavegador();

        using var respuesta = await navegador.EnviarFormularioAsync("/Cuenta/Registro", "/Cuenta/Registro", new()
        {
            ["Email"] = CorreoNuevo(),
            ["Password"] = "abcdefgh",
            ["ConfirmarPassword"] = "abcdefgh",
        });

        var html = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("La contraseña debe incluir al menos un número.", html, StringComparison.Ordinal);
        Assert.Contains("La contraseña debe incluir al menos una mayúscula.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_ContrasenaIncorrecta_MuestraUnErrorGenerico()
    {
        var correo = CorreoNuevo();
        using (var registro = factory.CrearNavegador())
        {
            await registro.RegistrarAsync(correo);
        }

        using var navegador = factory.CrearNavegador();
        using var respuesta = await navegador.EnviarFormularioAsync("/Cuenta/Login", "/Cuenta/Login", new()
        {
            ["Email"] = correo,
            ["Password"] = "Incorrecta#1",
        });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("El correo o la contraseña no son correctos.", WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync(Ct)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://sitio-malicioso.example/robar", "/Documentos")]
    [InlineData("//sitio-malicioso.example", "/Documentos")]
    [InlineData("/Documentos/Crear", "/Documentos/Crear")]
    public async Task Login_SoloRedirigeARutasLocales(string returnUrl, string destinoEsperado)
    {
        var correo = CorreoNuevo();
        using (var registro = factory.CrearNavegador())
        {
            await registro.RegistrarAsync(correo);
        }

        using var navegador = factory.CrearNavegador();
        using var respuesta = await navegador.EnviarFormularioAsync(
            "/Cuenta/Login", $"/Cuenta/Login?returnUrl={Uri.EscapeDataString(returnUrl)}",
            new() { ["Email"] = correo, ["Password"] = ClienteNavegador.PasswordPrueba });

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Equal(destinoEsperado, respuesta.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task FlujoCompleto_CrearEditarCompararYRestaurar()
    {
        using var navegador = factory.CrearNavegador();
        await navegador.RegistrarAsync(CorreoNuevo());

        var id = await navegador.CrearDocumentoAsync("Plan", "lunes\nmartes");
        Assert.Contains("lunes\nmartes", await navegador.GetHtmlAsync($"/Documentos/Detalles/{id}"), StringComparison.Ordinal);

        using (var edicion = await navegador.EnviarFormularioAsync($"/Documentos/Editar/{id}", $"/Documentos/Editar/{id}", new()
        {
            ["VersionBase"] = "1",
            ["Titulo"] = "Plan",
            ["Contenido"] = "lunes\nmiércoles",
            ["ComentarioCambio"] = "Cambio el martes",
        }))
        {
            Assert.Equal(HttpStatusCode.Redirect, edicion.StatusCode);
        }

        var historial = await navegador.GetHtmlAsync($"/Documentos/Historial/{id}");
        Assert.Contains("Cambio el martes", historial, StringComparison.Ordinal);

        var comparacion = await navegador.GetHtmlAsync($"/Documentos/Comparar/{id}?desde=1&hasta=2");
        Assert.Contains("+1", comparacion, StringComparison.Ordinal);
        Assert.Contains("miércoles", comparacion, StringComparison.Ordinal);

        using (var restauracion = await navegador.EnviarFormularioAsync($"/Documentos/Historial/{id}", $"/Documentos/Restaurar/{id}?numero=1", []))
        {
            Assert.Equal(HttpStatusCode.Redirect, restauracion.StatusCode);
        }

        var detalles = await navegador.GetHtmlAsync($"/Documentos/Detalles/{id}");
        Assert.Contains("Versión 1 restaurada como versión 3.", detalles, StringComparison.Ordinal);
        Assert.Contains("lunes\nmartes", detalles, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Editar_SobreVersionAntigua_MuestraAvisoDeConflicto()
    {
        using var navegador = factory.CrearNavegador();
        await navegador.RegistrarAsync(CorreoNuevo());
        var id = await navegador.CrearDocumentoAsync("Doc", "v1");
        var campos = new Dictionary<string, string> { ["VersionBase"] = "1", ["Titulo"] = "Doc", ["Contenido"] = "v2" };
        using (var primera = await navegador.EnviarFormularioAsync($"/Documentos/Editar/{id}", $"/Documentos/Editar/{id}", campos))
        {
            Assert.Equal(HttpStatusCode.Redirect, primera.StatusCode);
        }

        campos["Contenido"] = "otra edición sobre v1";
        using var segunda = await navegador.EnviarFormularioAsync($"/Documentos/Editar/{id}", $"/Documentos/Editar/{id}", campos);

        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        Assert.Contains("Alguien guardó la versión 2 mientras editabas.", WebUtility.HtmlDecode(await segunda.Content.ReadAsStringAsync(Ct)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DocumentoAjeno_DevuelveNotFoundEnTodasLasRutas()
    {
        using var ana = factory.CrearNavegador();
        await ana.RegistrarAsync(CorreoNuevo());
        var id = await ana.CrearDocumentoAsync("Privado de Ana", "secreto");

        using var beto = factory.CrearNavegador();
        await beto.RegistrarAsync(CorreoNuevo());

        foreach (var url in new[]
        {
            $"/Documentos/Detalles/{id}", $"/Documentos/Editar/{id}", $"/Documentos/Historial/{id}",
            $"/Documentos/Version/{id}?numero=1", $"/Documentos/Comparar/{id}?desde=1&hasta=1", $"/Documentos/Eliminar/{id}",
        })
        {
            using var respuesta = await beto.GetAsync(url);
            Assert.True(respuesta.StatusCode == HttpStatusCode.NotFound, $"{url} devolvió {respuesta.StatusCode}");
        }

        Assert.DoesNotContain("Privado de Ana", await beto.GetHtmlAsync("/Documentos"), StringComparison.Ordinal);

        using var eliminar = await beto.EnviarFormularioAsync("/Documentos", $"/Documentos/Eliminar/{id}", []);
        Assert.Equal(HttpStatusCode.NotFound, eliminar.StatusCode);
        Assert.Contains("secreto", await ana.GetHtmlAsync($"/Documentos/Detalles/{id}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostSinTokenAntifalsificacion_SeRechaza()
    {
        using var navegador = factory.CrearNavegador();
        await navegador.RegistrarAsync(CorreoNuevo());
        var id = await navegador.CrearDocumentoAsync("Doc", "contenido");

        using var contenido = new FormUrlEncodedContent([]);
        using var respuesta = await navegador.Http.PostAsync(new Uri($"/Documentos/Eliminar/{id}", UriKind.Relative), contenido, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("contenido", await navegador.GetHtmlAsync($"/Documentos/Detalles/{id}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Crear_ConDatosInvalidos_MuestraLosErroresDeValidacion()
    {
        using var navegador = factory.CrearNavegador();
        await navegador.RegistrarAsync(CorreoNuevo());

        using var respuesta = await navegador.EnviarFormularioAsync("/Documentos/Crear", "/Documentos/Crear", new()
        {
            ["Titulo"] = new string('x', 201),
            ["Contenido"] = string.Empty,
        });

        var html = WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync(Ct));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("El título no puede superar los 200 caracteres.", html, StringComparison.Ordinal);
        Assert.Contains("El contenido es obligatorio.", html, StringComparison.Ordinal);
    }
}
