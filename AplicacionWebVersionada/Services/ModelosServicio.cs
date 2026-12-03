namespace AplicacionWebVersionada.Services;

/// <summary>
/// Usuario que realiza una operación. El servicio lo usa para aplicar los permisos:
/// cada usuario ve sus documentos y un administrador ve todos.
/// </summary>
/// <param name="Id">Identificador del usuario.</param>
/// <param name="EsAdmin">Indica si el usuario tiene el rol de administrador.</param>
public sealed record UsuarioActual(string Id, bool EsAdmin);

/// <summary>
/// Datos de un documento para mostrarlo en el listado.
/// </summary>
/// <param name="Id">Identificador del documento.</param>
/// <param name="Titulo">Título actual.</param>
/// <param name="NumeroVersion">Número de la versión actual.</param>
/// <param name="FechaModificacion">Fecha de la última modificación (UTC).</param>
/// <param name="Propietario">Nombre de usuario del dueño.</param>
public sealed record ResumenDocumento(int Id, string Titulo, int NumeroVersion, DateTime FechaModificacion, string? Propietario);

/// <summary>
/// Datos de un cambio que se quiere guardar como versión nueva.
/// </summary>
/// <param name="Titulo">Título nuevo.</param>
/// <param name="Contenido">Contenido nuevo.</param>
/// <param name="ComentarioCambio">Descripción opcional del cambio.</param>
public sealed record CambioDocumento(string Titulo, string Contenido, string? ComentarioCambio);

/// <summary>Resultado posible al editar un documento.</summary>
public enum EstadoEdicion
{
    /// <summary>Se guardó una versión nueva.</summary>
    Actualizado,

    /// <summary>El título y el contenido no cambiaron, así que no se creó versión.</summary>
    SinCambios,

    /// <summary>Otra persona guardó una versión después de que se abriera el formulario.</summary>
    Conflicto,

    /// <summary>El documento no existe o el usuario no tiene acceso.</summary>
    NoEncontrado,
}

/// <summary>
/// Resultado de una edición.
/// </summary>
/// <param name="Estado">Qué pasó con la edición.</param>
/// <param name="NumeroVersion">Número de la versión actual del documento después de la operación.</param>
public sealed record ResultadoEdicion(EstadoEdicion Estado, int NumeroVersion);
