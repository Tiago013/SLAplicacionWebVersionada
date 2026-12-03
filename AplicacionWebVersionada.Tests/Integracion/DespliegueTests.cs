using System.Net;

namespace AplicacionWebVersionada.Tests.Integracion;

/// <summary>Comprobación de salud y comportamiento por defecto del modo demo.</summary>
public class DespliegueTests(AplicacionFactory factory) : IClassFixture<AplicacionFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Salud_RespondeHealthy()
    {
        using var navegador = factory.CrearNavegador();

        using var respuesta = await navegador.GetAsync("/salud");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Healthy", await respuesta.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task DemoDesactivada_NoHayBotonYLaAccionDevuelve404()
    {
        using var navegador = factory.CrearNavegador();

        Assert.DoesNotContain("cuenta demo", await navegador.GetHtmlAsync("/Cuenta/Login"), StringComparison.Ordinal);
        using var respuesta = await navegador.EnviarFormularioAsync("/Cuenta/Login", "/Cuenta/Demo", []);
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}

/// <summary>La aplicación con el modo demo activado, como en el despliegue público.</summary>
public class DemoTests(DemoAplicacionFactory factory) : IClassFixture<DemoAplicacionFactory>
{
    [Fact]
    public async Task BotonDemo_EntraEnLaCuentaConDocumentosDeEjemplo()
    {
        using var navegador = factory.CrearNavegador();
        Assert.Contains("Probar con la cuenta demo", await navegador.GetHtmlAsync("/Cuenta/Login"), StringComparison.Ordinal);

        using var respuesta = await navegador.EnviarFormularioAsync("/Cuenta/Login", "/Cuenta/Demo", []);

        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        var listado = await navegador.GetHtmlAsync("/Documentos");
        Assert.Contains("Estás en la cuenta de demostración.", listado, StringComparison.Ordinal);
        Assert.Contains("Plan de estudio semanal", listado, StringComparison.Ordinal);
        Assert.Contains("Acta de reunión del equipo", listado, StringComparison.Ordinal);
        Assert.Contains("v3</span>", listado, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DocumentosDeEjemplo_TienenHistorialComparable()
    {
        using var navegador = factory.CrearNavegador();
        using (await navegador.EnviarFormularioAsync("/Cuenta/Login", "/Cuenta/Demo", []))
        {
        }

        var listado = await navegador.GetHtmlAsync("/Documentos");
        var id = System.Text.RegularExpressions.Regex.Match(listado, @"/Documentos/Detalles/(\d+)"">Plan de estudio semanal").Groups[1].Value;

        var comparacion = await navegador.GetHtmlAsync($"/Documentos/Comparar/{id}?desde=1&hasta=3");
        Assert.Contains("Sábado: proyecto del portafolio", comparacion, StringComparison.Ordinal);
        Assert.Contains("diff-agregada", comparacion, StringComparison.Ordinal);
        Assert.Contains("diff-eliminada", comparacion, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReiniciarLaInicializacion_NoDuplicaLosDocumentos()
    {
        await Data.DbInicializador.InicializarAsync(factory.Services);

        using var navegador = factory.CrearNavegador();
        using (await navegador.EnviarFormularioAsync("/Cuenta/Login", "/Cuenta/Demo", []))
        {
        }

        var listado = await navegador.GetHtmlAsync("/Documentos");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(listado, ">Plan de estudio semanal<"));
    }
}
