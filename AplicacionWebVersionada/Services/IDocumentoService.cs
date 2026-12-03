using AplicacionWebVersionada.Models;

namespace AplicacionWebVersionada.Services;

/// <summary>
/// Casos de uso de los documentos y su historial de versiones.
/// Todas las operaciones comprueban que el usuario tenga acceso al documento:
/// si no lo tiene, se comportan como si el documento no existiera.
/// </summary>
public interface IDocumentoService
{
    /// <summary>Lista los documentos visibles para el usuario, del más reciente al más antiguo.</summary>
    /// <param name="usuario">Usuario que consulta.</param>
    /// <param name="busqueda">Texto opcional que debe aparecer en el título.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Los documentos encontrados.</returns>
    Task<IReadOnlyList<ResumenDocumento>> ListarAsync(UsuarioActual usuario, string? busqueda, CancellationToken cancellationToken = default);

    /// <summary>Obtiene un documento.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="usuario">Usuario que consulta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>El documento, o <see langword="null"/> si no existe o el usuario no tiene acceso.</returns>
    Task<Documento?> ObtenerAsync(int id, UsuarioActual usuario, CancellationToken cancellationToken = default);

    /// <summary>Crea un documento y su versión 1.</summary>
    /// <param name="datos">Título, contenido y comentario de la primera versión.</param>
    /// <param name="usuario">Usuario que será el dueño.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>El documento creado.</returns>
    Task<Documento> CrearAsync(CambioDocumento datos, UsuarioActual usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda un cambio como versión nueva. Si el documento ya no está en <paramref name="versionBase"/>,
    /// devuelve <see cref="EstadoEdicion.Conflicto"/> para no pisar el trabajo de otra persona.
    /// </summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="versionBase">Versión que el usuario tenía abierta al editar.</param>
    /// <param name="cambio">Datos nuevos.</param>
    /// <param name="usuario">Usuario que edita.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>El resultado de la edición.</returns>
    Task<ResultadoEdicion> EditarAsync(int id, int versionBase, CambioDocumento cambio, UsuarioActual usuario, CancellationToken cancellationToken = default);

    /// <summary>Obtiene todas las versiones de un documento, de la más nueva a la más antigua.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="usuario">Usuario que consulta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Las versiones, o <see langword="null"/> si el documento no existe o el usuario no tiene acceso.</returns>
    Task<IReadOnlyList<VersionDocumento>?> ObtenerHistorialAsync(int id, UsuarioActual usuario, CancellationToken cancellationToken = default);

    /// <summary>Obtiene una versión concreta de un documento.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="numero">Número de versión.</param>
    /// <param name="usuario">Usuario que consulta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La versión, o <see langword="null"/> si no existe o el usuario no tiene acceso.</returns>
    Task<VersionDocumento?> ObtenerVersionAsync(int id, int numero, UsuarioActual usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restaura una versión anterior creando una versión nueva con su contenido.
    /// El historial no se reescribe, igual que <c>git revert</c>.
    /// </summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="numero">Número de la versión que se restaura.</param>
    /// <param name="usuario">Usuario que restaura.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>El resultado; <see cref="EstadoEdicion.SinCambios"/> si la versión ya coincide con la actual.</returns>
    Task<ResultadoEdicion> RestaurarAsync(int id, int numero, UsuarioActual usuario, CancellationToken cancellationToken = default);

    /// <summary>Elimina un documento con todo su historial.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="usuario">Usuario que elimina.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><see langword="true"/> si se eliminó.</returns>
    Task<bool> EliminarAsync(int id, UsuarioActual usuario, CancellationToken cancellationToken = default);
}
