using Microsoft.AspNetCore.Identity;

namespace AplicacionWebVersionada.Models;

/// <summary>
/// Documento de texto con historial de versiones. Guarda el estado actual;
/// cada cambio queda registrado como una <see cref="VersionDocumento"/>.
/// </summary>
public class Documento
{
    /// <summary>Longitud máxima del título.</summary>
    public const int LongitudMaximaTitulo = 200;

    /// <summary>Longitud máxima del contenido, en caracteres.</summary>
    public const int LongitudMaximaContenido = 100_000;

    /// <summary>Identificador del documento.</summary>
    public int Id { get; set; }

    /// <summary>Título actual.</summary>
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Contenido actual.</summary>
    public string Contenido { get; set; } = string.Empty;

    /// <summary>Número de la versión actual. Empieza en 1 y aumenta con cada cambio.</summary>
    public int NumeroVersion { get; set; }

    /// <summary>Identificador del usuario dueño del documento.</summary>
    public string PropietarioId { get; set; } = string.Empty;

    /// <summary>Usuario dueño del documento.</summary>
    public IdentityUser? Propietario { get; set; }

    /// <summary>Fecha de creación (UTC).</summary>
    public DateTime FechaCreacion { get; set; }

    /// <summary>Fecha de la última modificación (UTC).</summary>
    public DateTime FechaModificacion { get; set; }

    /// <summary>Versiones guardadas del documento.</summary>
    public ICollection<VersionDocumento> Versiones { get; } = [];
}
