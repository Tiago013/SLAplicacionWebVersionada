using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace AplicacionWebVersionada.Tests.Integracion;

/// <summary>
/// Arranca la aplicación completa en memoria con una base SQLite en memoria propia.
/// La conexión "ancla" mantiene viva la base mientras dure la fábrica.
/// </summary>
public class AplicacionFactory : WebApplicationFactory<Program>
{
    private readonly string _cadenaConexion = $"Data Source=file:pruebas-{Guid.NewGuid():N}?mode=memory&cache=shared";
    private readonly SqliteConnection _ancla;

    public AplicacionFactory()
    {
        _ancla = new SqliteConnection(_cadenaConexion);
        _ancla.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _cadenaConexion);
        foreach (var (clave, valor) in ConfiguracionExtra)
        {
            builder.UseSetting(clave, valor);
        }
    }

    /// <summary>Configuración adicional para variantes de la aplicación (por ejemplo, con el modo demo).</summary>
    protected virtual IEnumerable<(string Clave, string Valor)> ConfiguracionExtra => [];

    /// <summary>Cliente HTTP con cookies y sin seguir redirecciones, para poder comprobarlas.</summary>
    /// <param name="https">Si es <see langword="true"/>, las peticiones llegan como HTTPS.</param>
    public ClienteNavegador CrearNavegador(bool https = false) =>
        new(CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri(https ? "https://localhost" : "http://localhost"),
        }));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _ancla.Dispose();
        }
    }
}

/// <summary>La aplicación con el modo demo activado.</summary>
public sealed class DemoAplicacionFactory : AplicacionFactory
{
    protected override IEnumerable<(string Clave, string Valor)> ConfiguracionExtra => [("Demo:Habilitada", "true")];
}
