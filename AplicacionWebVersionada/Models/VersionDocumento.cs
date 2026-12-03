using Microsoft.AspNetCore.Identity;

namespace AplicacionWebVersionada.Models;

/// <summary>
/// Copia inmutable de un documento en un momento dado. Las versiones nunca se modifican
/// ni se borran por separado: restaurar una versión crea una versión nueva.
/// </summary>
public class VersionDocumento
{
    /// <summary>Longitud máxima del comentario de cambio.</summary>
    public const int LongitudMaximaComentario = 500;

    /// <summary>Identificador de la versión.</summary>
    public int Id { get; set; }

    /// <summary>Documento al que pertenece la versión.</summary>
    public int DocumentoId { get; set; }

    /// <summary>Documento al que pertenece la versión.</summary>
    public Documento? Documento { get; set; }

    /// <summary>Número de versión, único dentro del documento.</summary>
    public int Numero { get; set; }

    /// <summary>Título en esta versión.</summary>
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Contenido en esta versión.</summary>
    public string Contenido { get; set; } = string.Empty;

    /// <summary>Descripción opcional del cambio, como el mensaje de un commit.</summary>
    public string? ComentarioCambio { get; set; }

    /// <summary>Si la versión se creó al restaurar otra, el número de la versión restaurada.</summary>
    public int? RestauradaDesde { get; set; }

    /// <summary>Identificador del usuario que creó la versión.</summary>
    public string AutorId { get; set; } = string.Empty;

    /// <summary>Usuario que creó la versión.</summary>
    public IdentityUser? Autor { get; set; }

    /// <summary>Fecha de creación de la versión (UTC).</summary>
    public DateTime Fecha { get; set; }
}
