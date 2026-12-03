using System.ComponentModel.DataAnnotations;
using AplicacionWebVersionada.Models;
using AplicacionWebVersionada.Services;

namespace AplicacionWebVersionada.ViewModels;

/// <summary>Datos de la página con el listado de documentos.</summary>
/// <param name="Documentos">Documentos visibles para el usuario.</param>
/// <param name="Busqueda">Texto de búsqueda aplicado, si lo hay.</param>
/// <param name="MostrarPropietario">Indica si se muestra la columna del dueño (solo para administradores).</param>
public sealed record ListadoDocumentosViewModel(IReadOnlyList<ResumenDocumento> Documentos, string? Busqueda, bool MostrarPropietario);

/// <summary>Datos del formulario para crear o editar un documento.</summary>
public class DocumentoFormularioViewModel
{
    /// <summary>Identificador del documento; 0 al crear.</summary>
    public int Id { get; set; }

    /// <summary>Versión que el usuario tenía abierta, para detectar ediciones simultáneas.</summary>
    public int VersionBase { get; set; }

    /// <summary>Título del documento.</summary>
    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(Documento.LongitudMaximaTitulo, ErrorMessage = "El título no puede superar los {1} caracteres.")]
    [Display(Name = "Título")]
    public string Titulo { get; set; } = string.Empty;

    /// <summary>Contenido del documento.</summary>
    [Required(ErrorMessage = "El contenido es obligatorio.")]
    [StringLength(Documento.LongitudMaximaContenido, ErrorMessage = "El contenido no puede superar los {1} caracteres.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Contenido")]
    public string Contenido { get; set; } = string.Empty;

    /// <summary>Descripción opcional del cambio.</summary>
    [StringLength(VersionDocumento.LongitudMaximaComentario, ErrorMessage = "El comentario no puede superar los {1} caracteres.")]
    [Display(Name = "Comentario del cambio")]
    public string? ComentarioCambio { get; set; }
}

/// <summary>Datos de la página de historial de un documento.</summary>
/// <param name="Documento">Documento consultado.</param>
/// <param name="Versiones">Versiones, de la más nueva a la más antigua.</param>
public sealed record HistorialViewModel(Documento Documento, IReadOnlyList<VersionDocumento> Versiones);

/// <summary>Datos de la página que muestra una versión concreta.</summary>
/// <param name="Documento">Documento al que pertenece la versión.</param>
/// <param name="Version">Versión mostrada.</param>
public sealed record VersionViewModel(Documento Documento, VersionDocumento Version);

/// <summary>Datos de la página de comparación entre dos versiones.</summary>
/// <param name="Documento">Documento comparado.</param>
/// <param name="Anterior">Versión de partida.</param>
/// <param name="Nueva">Versión de llegada.</param>
/// <param name="Lineas">Diferencias línea a línea.</param>
public sealed record ComparacionViewModel(Documento Documento, VersionDocumento Anterior, VersionDocumento Nueva, IReadOnlyList<LineaDiferencia> Lineas)
{
    /// <summary>Número de líneas agregadas.</summary>
    public int Agregadas => Lineas.Count(l => l.Tipo == TipoLinea.Agregada);

    /// <summary>Número de líneas eliminadas.</summary>
    public int Eliminadas => Lineas.Count(l => l.Tipo == TipoLinea.Eliminada);

    /// <summary>Indica si el título cambió entre las dos versiones.</summary>
    public bool TituloCambio => Anterior.Titulo != Nueva.Titulo;
}
