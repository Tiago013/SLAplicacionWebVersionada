using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace AplicacionWebVersionada.Tests.Integracion;

/// <summary>
/// Arranca la aplicación completa en memoria con una base SQLite en memoria propia.
/// La conexión "ancla" mantiene viva la base mientras dure la fábrica.
/// </summary>
public sealed class AplicacionFactory : WebApplicationFactory<Program>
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
    }

    /// <summary>Cliente HTTP con cookies y sin seguir redirecciones, para poder comprobarlas.</summary>
    public ClienteNavegador CrearNavegador() =>
        new(CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _ancla.Dispose();
        }
    }
}
