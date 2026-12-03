using AplicacionWebVersionada.Data;
using AplicacionWebVersionada.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace AplicacionWebVersionada.Tests.Unitarias;

/// <summary>
/// Pruebas del servicio contra una base SQLite en memoria (la misma que en producción),
/// para cubrir de verdad el índice único, LIKE y las relaciones. Cada prueba tiene su propia base.
/// </summary>
public sealed class DocumentoServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Inicio = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _conexion = new("DataSource=:memory:");
    private readonly FakeTimeProvider _reloj = new(Inicio);

    private readonly UsuarioActual _ana = new("ana", EsAdmin: false);
    private readonly UsuarioActual _beto = new("beto", EsAdmin: false);
    private readonly UsuarioActual _admin = new("admin", EsAdmin: true);

    private AppDbContext _db = null!;
    private DocumentoService _servicio = null!;

    public async ValueTask InitializeAsync()
    {
        await _conexion.OpenAsync(TestContext.Current.CancellationToken);
        _db = NuevoContexto();
        await _db.Database.MigrateAsync(TestContext.Current.CancellationToken);

        foreach (var id in new[] { "ana", "beto", "admin" })
        {
            _db.Users.Add(new IdentityUser { Id = id, UserName = $"{id}@prueba.test", Email = $"{id}@prueba.test" });
        }

        await _db.SaveChangesAsync(TestContext.Current.CancellationToken);
        _servicio = new DocumentoService(_db, _reloj, NullLogger<DocumentoService>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
        await _conexion.DisposeAsync();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppDbContext NuevoContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options);

    private Task<Models.Documento> CrearAsync(UsuarioActual usuario, string titulo = "Notas", string contenido = "uno\ndos") =>
        _servicio.CrearAsync(new CambioDocumento(titulo, contenido, null), usuario, Ct);

    // ---------- Crear ----------

    [Fact]
    public async Task Crear_GuardaElDocumentoYSuVersion1()
    {
        var documento = await _servicio.CrearAsync(new CambioDocumento("  Plan  ", "a\r\nb", "  Primer borrador "), _ana, Ct);

        await using var db = NuevoContexto();
        var guardado = await db.Documentos.Include(d => d.Versiones).SingleAsync(d => d.Id == documento.Id, Ct);
        Assert.Equal("Plan", guardado.Titulo);
        Assert.Equal("a\nb", guardado.Contenido);
        Assert.Equal(1, guardado.NumeroVersion);
        Assert.Equal("ana", guardado.PropietarioId);
        Assert.Equal(Inicio.UtcDateTime, guardado.FechaCreacion);

        var version = Assert.Single(guardado.Versiones);
        Assert.Equal(1, version.Numero);
        Assert.Equal("Primer borrador", version.ComentarioCambio);
        Assert.Equal("ana", version.AutorId);
        Assert.Null(version.RestauradaDesde);
    }

    [Fact]
    public async Task Crear_ComentarioEnBlanco_SeGuardaComoNulo()
    {
        var documento = await _servicio.CrearAsync(new CambioDocumento("T", "c", "   "), _ana, Ct);

        var version = await _servicio.ObtenerVersionAsync(documento.Id, 1, _ana, Ct);
        Assert.Null(version!.ComentarioCambio);
    }

    // ---------- Editar ----------

    [Fact]
    public async Task Editar_CreaUnaVersionNuevaConLaFechaActual()
    {
        var documento = await CrearAsync(_ana);
        _reloj.Advance(TimeSpan.FromHours(2));

        var resultado = await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "uno\ntres", "Cambio"), _ana, Ct);

        Assert.Equal(new ResultadoEdicion(EstadoEdicion.Actualizado, 2), resultado);
        var actual = await _servicio.ObtenerAsync(documento.Id, _ana, Ct);
        Assert.Equal("uno\ntres", actual!.Contenido);
        Assert.Equal(Inicio.AddHours(2).UtcDateTime, actual.FechaModificacion);
        Assert.Equal(Inicio.UtcDateTime, actual.FechaCreacion);

        var v1 = await _servicio.ObtenerVersionAsync(documento.Id, 1, _ana, Ct);
        Assert.Equal("uno\ndos", v1!.Contenido);
    }

    [Fact]
    public async Task Editar_SinCambios_NoCreaVersion()
    {
        var documento = await CrearAsync(_ana);

        var resultado = await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento(" Notas ", "uno\r\ndos", "nada"), _ana, Ct);

        Assert.Equal(new ResultadoEdicion(EstadoEdicion.SinCambios, 1), resultado);
        Assert.Single((await _servicio.ObtenerHistorialAsync(documento.Id, _ana, Ct))!);
    }

    [Fact]
    public async Task Editar_ConVersionBaseAntigua_DevuelveConflictoYNoGuarda()
    {
        var documento = await CrearAsync(_ana);
        await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "v2", null), _ana, Ct);

        var resultado = await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "pisando v2", null), _ana, Ct);

        Assert.Equal(new ResultadoEdicion(EstadoEdicion.Conflicto, 2), resultado);
        Assert.Equal("v2", (await _servicio.ObtenerAsync(documento.Id, _ana, Ct))!.Contenido);
    }

    [Fact]
    public async Task Editar_GuardadoSimultaneo_ElSegundoEsConflictoPorElIndiceUnico()
    {
        var documento = await CrearAsync(_ana);

        // Otro proceso ya guardó la versión 2 sin que este contexto se entere.
        await using (var otro = NuevoContexto())
        {
            var servicioOtro = new DocumentoService(otro, _reloj, NullLogger<DocumentoService>.Instance);
            var cargado = await _db.Documentos.SingleAsync(d => d.Id == documento.Id, Ct);
            Assert.Equal(1, cargado.NumeroVersion);
            await servicioOtro.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "del otro", null), _ana, Ct);
        }

        // Este contexto aún tiene el documento en la versión 1 en su caché de seguimiento.
        var resultado = await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "mío", null), _ana, Ct);

        Assert.Equal(new ResultadoEdicion(EstadoEdicion.Conflicto, 2), resultado);
        await using var db = NuevoContexto();
        Assert.Equal("del otro", (await db.Documentos.SingleAsync(d => d.Id == documento.Id, Ct)).Contenido);
    }

    [Fact]
    public async Task Editar_DocumentoAjeno_NoEncontrado()
    {
        var documento = await CrearAsync(_ana);

        var resultado = await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("x", "y", null), _beto, Ct);

        Assert.Equal(EstadoEdicion.NoEncontrado, resultado.Estado);
    }

    [Fact]
    public async Task Editar_ElAdministradorPuedeEditarDocumentosAjenos()
    {
        var documento = await CrearAsync(_ana);

        var resultado = await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "revisado", null), _admin, Ct);

        Assert.Equal(EstadoEdicion.Actualizado, resultado.Estado);
        var version = await _servicio.ObtenerVersionAsync(documento.Id, 2, _ana, Ct);
        Assert.Equal("admin", version!.AutorId);
    }

    // ---------- Listar ----------

    [Fact]
    public async Task Listar_CadaUsuarioVeSoloLosSuyos_YElAdminVeTodos()
    {
        await CrearAsync(_ana, "De Ana");
        await CrearAsync(_beto, "De Beto");

        Assert.Equal(["De Ana"], (await _servicio.ListarAsync(_ana, null, Ct)).Select(d => d.Titulo));
        Assert.Equal(["De Beto"], (await _servicio.ListarAsync(_beto, null, Ct)).Select(d => d.Titulo));
        Assert.Equal(2, (await _servicio.ListarAsync(_admin, null, Ct)).Count);
    }

    [Fact]
    public async Task Listar_OrdenaPorUltimaModificacion()
    {
        var viejo = await CrearAsync(_ana, "Viejo");
        _reloj.Advance(TimeSpan.FromMinutes(1));
        await CrearAsync(_ana, "Nuevo");
        _reloj.Advance(TimeSpan.FromMinutes(1));
        await _servicio.EditarAsync(viejo.Id, 1, new CambioDocumento("Viejo", "editado", null), _ana, Ct);

        var lista = await _servicio.ListarAsync(_ana, null, Ct);

        Assert.Equal(["Viejo", "Nuevo"], lista.Select(d => d.Titulo));
        Assert.Equal("ana@prueba.test", lista[0].Propietario);
    }

    [Theory]
    [InlineData("plan", new[] { "Plan de estudio" })]
    [InlineData("  ESTUDIO ", new[] { "Plan de estudio" })]
    [InlineData("%", new[] { "100% listo" })]
    [InlineData("_", new string[0])]
    [InlineData("zzz", new string[0])]
    public async Task Listar_FiltraPorTitulo_TratandoLosComodinesComoTexto(string busqueda, string[] esperados)
    {
        await CrearAsync(_ana, "Plan de estudio");
        await CrearAsync(_ana, "100% listo");

        var lista = await _servicio.ListarAsync(_ana, busqueda, Ct);

        Assert.Equal(esperados, lista.Select(d => d.Titulo));
    }

    // ---------- Historial y versiones ----------

    [Fact]
    public async Task Historial_DeLaMasNuevaALaMasAntigua_ConAutor()
    {
        var documento = await CrearAsync(_ana);
        await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "v2", null), _ana, Ct);
        await _servicio.EditarAsync(documento.Id, 2, new CambioDocumento("Notas", "v3", null), _ana, Ct);

        var historial = await _servicio.ObtenerHistorialAsync(documento.Id, _ana, Ct);

        Assert.Equal([3, 2, 1], historial!.Select(v => v.Numero));
        Assert.All(historial!, v => Assert.Equal("ana@prueba.test", v.Autor!.UserName));
    }

    [Fact]
    public async Task HistorialYVersiones_DeDocumentoAjeno_SonNulos()
    {
        var documento = await CrearAsync(_ana);

        Assert.Null(await _servicio.ObtenerAsync(documento.Id, _beto, Ct));
        Assert.Null(await _servicio.ObtenerHistorialAsync(documento.Id, _beto, Ct));
        Assert.Null(await _servicio.ObtenerVersionAsync(documento.Id, 1, _beto, Ct));
        Assert.NotNull(await _servicio.ObtenerVersionAsync(documento.Id, 1, _admin, Ct));
    }

    // ---------- Restaurar ----------

    [Fact]
    public async Task Restaurar_CreaUnaVersionNuevaConElContenidoAntiguo()
    {
        var documento = await CrearAsync(_ana, "Título 1", "original");
        await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Título 2", "cambiado", null), _ana, Ct);

        var resultado = await _servicio.RestaurarAsync(documento.Id, 1, _ana, Ct);

        Assert.Equal(new ResultadoEdicion(EstadoEdicion.Actualizado, 3), resultado);
        var v3 = await _servicio.ObtenerVersionAsync(documento.Id, 3, _ana, Ct);
        Assert.Equal(("Título 1", "original", 1), (v3!.Titulo, v3.Contenido, v3.RestauradaDesde));
        Assert.Equal("Restaurada la versión 1", v3.ComentarioCambio);
        Assert.Equal(3, (await _servicio.ObtenerHistorialAsync(documento.Id, _ana, Ct))!.Count);
    }

    [Fact]
    public async Task Restaurar_VersionIgualALaActual_SinCambios()
    {
        var documento = await CrearAsync(_ana);

        var resultado = await _servicio.RestaurarAsync(documento.Id, 1, _ana, Ct);

        Assert.Equal(new ResultadoEdicion(EstadoEdicion.SinCambios, 1), resultado);
    }

    [Fact]
    public async Task Restaurar_VersionInexistenteODocumentoAjeno_NoEncontrado()
    {
        var documento = await CrearAsync(_ana);

        Assert.Equal(EstadoEdicion.NoEncontrado, (await _servicio.RestaurarAsync(documento.Id, 99, _ana, Ct)).Estado);
        Assert.Equal(EstadoEdicion.NoEncontrado, (await _servicio.RestaurarAsync(documento.Id, 1, _beto, Ct)).Estado);
    }

    // ---------- Eliminar ----------

    [Fact]
    public async Task Eliminar_BorraElDocumentoYTodasSusVersiones()
    {
        var documento = await CrearAsync(_ana);
        await _servicio.EditarAsync(documento.Id, 1, new CambioDocumento("Notas", "v2", null), _ana, Ct);

        Assert.True(await _servicio.EliminarAsync(documento.Id, _ana, Ct));

        await using var db = NuevoContexto();
        Assert.False(await db.Documentos.AnyAsync(Ct));
        Assert.False(await db.Versiones.AnyAsync(Ct));
    }

    [Fact]
    public async Task Eliminar_DocumentoAjeno_NoBorraNada()
    {
        var documento = await CrearAsync(_ana);

        Assert.False(await _servicio.EliminarAsync(documento.Id, _beto, Ct));
        Assert.NotNull(await _servicio.ObtenerAsync(documento.Id, _ana, Ct));
    }
}
