using AplicacionWebVersionada.Data;
using AplicacionWebVersionada.Models;
using Microsoft.EntityFrameworkCore;

namespace AplicacionWebVersionada.Services;

/// <summary>
/// Implementación de <see cref="IDocumentoService"/> con Entity Framework Core.
/// </summary>
/// <param name="db">Contexto de base de datos.</param>
/// <param name="reloj">Fuente de la fecha y hora actual; se inyecta para poder fijarla en las pruebas.</param>
/// <param name="logger">Logger del servicio.</param>
public sealed partial class DocumentoService(AppDbContext db, TimeProvider reloj, ILogger<DocumentoService> logger) : IDocumentoService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ResumenDocumento>> ListarAsync(UsuarioActual usuario, string? busqueda, CancellationToken cancellationToken = default)
    {
        var consulta = Visibles(usuario).AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var patron = $"%{EscaparLike(busqueda.Trim())}%";
            consulta = consulta.Where(d => EF.Functions.Like(d.Titulo, patron, "\\"));
        }

        return await consulta
            .OrderByDescending(d => d.FechaModificacion)
            .Select(d => new ResumenDocumento(d.Id, d.Titulo, d.NumeroVersion, d.FechaModificacion, d.Propietario!.UserName))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<Documento?> ObtenerAsync(int id, UsuarioActual usuario, CancellationToken cancellationToken = default) =>
        Visibles(usuario).AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<Documento> CrearAsync(CambioDocumento datos, UsuarioActual usuario, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(usuario);

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var documento = new Documento
        {
            Titulo = datos.Titulo.Trim(),
            Contenido = NormalizarSaltos(datos.Contenido),
            NumeroVersion = 1,
            PropietarioId = usuario.Id,
            FechaCreacion = ahora,
            FechaModificacion = ahora,
        };
        documento.Versiones.Add(NuevaVersion(documento, datos.ComentarioCambio, usuario.Id, ahora, restauradaDesde: null));

        db.Documentos.Add(documento);
        await db.SaveChangesAsync(cancellationToken);

        Log.DocumentoCreado(logger, documento.Id, usuario.Id);
        return documento;
    }

    /// <inheritdoc />
    public async Task<ResultadoEdicion> EditarAsync(int id, int versionBase, CambioDocumento cambio, UsuarioActual usuario, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cambio);

        var documento = await Visibles(usuario).FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (documento is null)
        {
            return new ResultadoEdicion(EstadoEdicion.NoEncontrado, 0);
        }

        if (documento.NumeroVersion != versionBase)
        {
            Log.ConflictoEdicion(logger, id, versionBase, documento.NumeroVersion);
            return new ResultadoEdicion(EstadoEdicion.Conflicto, documento.NumeroVersion);
        }

        return await GuardarVersionAsync(documento, cambio.Titulo.Trim(), NormalizarSaltos(cambio.Contenido), cambio.ComentarioCambio, usuario, restauradaDesde: null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VersionDocumento>?> ObtenerHistorialAsync(int id, UsuarioActual usuario, CancellationToken cancellationToken = default)
    {
        if (!await Visibles(usuario).AnyAsync(d => d.Id == id, cancellationToken))
        {
            return null;
        }

        return await db.Versiones
            .AsNoTracking()
            .Include(v => v.Autor)
            .Where(v => v.DocumentoId == id)
            .OrderByDescending(v => v.Numero)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<VersionDocumento?> ObtenerVersionAsync(int id, int numero, UsuarioActual usuario, CancellationToken cancellationToken = default) =>
        db.Versiones
            .AsNoTracking()
            .Include(v => v.Autor)
            .Where(v => v.DocumentoId == id && v.Numero == numero)
            .Where(v => usuario.EsAdmin || v.Documento!.PropietarioId == usuario.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<ResultadoEdicion> RestaurarAsync(int id, int numero, UsuarioActual usuario, CancellationToken cancellationToken = default)
    {
        var documento = await Visibles(usuario).FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (documento is null)
        {
            return new ResultadoEdicion(EstadoEdicion.NoEncontrado, 0);
        }

        var version = await db.Versiones
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.DocumentoId == id && v.Numero == numero, cancellationToken);
        if (version is null)
        {
            return new ResultadoEdicion(EstadoEdicion.NoEncontrado, documento.NumeroVersion);
        }

        var resultado = await GuardarVersionAsync(documento, version.Titulo, version.Contenido, $"Restaurada la versión {numero}", usuario, restauradaDesde: numero, cancellationToken);
        if (resultado.Estado == EstadoEdicion.Actualizado)
        {
            Log.VersionRestaurada(logger, id, numero, resultado.NumeroVersion);
        }

        return resultado;
    }

    /// <inheritdoc />
    public async Task<bool> EliminarAsync(int id, UsuarioActual usuario, CancellationToken cancellationToken = default)
    {
        var documento = await Visibles(usuario).FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (documento is null)
        {
            return false;
        }

        db.Documentos.Remove(documento);
        await db.SaveChangesAsync(cancellationToken);

        Log.DocumentoEliminado(logger, id, usuario.Id);
        return true;
    }

    private IQueryable<Documento> Visibles(UsuarioActual usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        return usuario.EsAdmin ? db.Documentos : db.Documentos.Where(d => d.PropietarioId == usuario.Id);
    }

    private async Task<ResultadoEdicion> GuardarVersionAsync(
        Documento documento, string titulo, string contenido, string? comentario, UsuarioActual usuario, int? restauradaDesde, CancellationToken cancellationToken)
    {
        if (documento.Titulo == titulo && documento.Contenido == contenido)
        {
            return new ResultadoEdicion(EstadoEdicion.SinCambios, documento.NumeroVersion);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        documento.Titulo = titulo;
        documento.Contenido = contenido;
        documento.NumeroVersion++;
        documento.FechaModificacion = ahora;
        db.Versiones.Add(NuevaVersion(documento, comentario, usuario.Id, ahora, restauradaDesde));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Dos guardados simultáneos sobre la misma versión base chocan con el índice único
            // (DocumentoId, Numero): el segundo se trata como un conflicto de edición.
            db.ChangeTracker.Clear();
            var actual = await db.Documentos.AsNoTracking().Where(d => d.Id == documento.Id).Select(d => d.NumeroVersion).FirstAsync(cancellationToken);
            Log.ConflictoEdicion(logger, documento.Id, documento.NumeroVersion - 1, actual);
            return new ResultadoEdicion(EstadoEdicion.Conflicto, actual);
        }

        Log.VersionGuardada(logger, documento.Id, documento.NumeroVersion, usuario.Id);
        return new ResultadoEdicion(EstadoEdicion.Actualizado, documento.NumeroVersion);
    }

    private static VersionDocumento NuevaVersion(Documento documento, string? comentario, string autorId, DateTime fecha, int? restauradaDesde) => new()
    {
        Documento = documento,
        Numero = documento.NumeroVersion,
        Titulo = documento.Titulo,
        Contenido = documento.Contenido,
        ComentarioCambio = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim(),
        RestauradaDesde = restauradaDesde,
        AutorId = autorId,
        Fecha = fecha,
    };

    private static string NormalizarSaltos(string texto) => texto.ReplaceLineEndings("\n");

    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Information, Message = "Documento {DocumentoId} creado por {UsuarioId}")]
        public static partial void DocumentoCreado(ILogger logger, int documentoId, string usuarioId);

        [LoggerMessage(Level = LogLevel.Information, Message = "Documento {DocumentoId}: versión {Numero} guardada por {UsuarioId}")]
        public static partial void VersionGuardada(ILogger logger, int documentoId, int numero, string usuarioId);

        [LoggerMessage(Level = LogLevel.Information, Message = "Documento {DocumentoId}: versión {Restaurada} restaurada como versión {Nueva}")]
        public static partial void VersionRestaurada(ILogger logger, int documentoId, int restaurada, int nueva);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Documento {DocumentoId}: conflicto de edición (versión base {Base}, versión actual {Actual})")]
        public static partial void ConflictoEdicion(ILogger logger, int documentoId, int @base, int actual);

        [LoggerMessage(Level = LogLevel.Information, Message = "Documento {DocumentoId} eliminado por {UsuarioId}")]
        public static partial void DocumentoEliminado(ILogger logger, int documentoId, string usuarioId);
    }
}
