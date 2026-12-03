namespace AplicacionWebVersionada.Models;

/// <summary>
/// Datos que muestra la página de error.
/// </summary>
public class ErrorViewModel
{
    /// <summary>
    /// Identificador de la solicitud que falló, útil para buscarla en los logs.
    /// </summary>
    public string? RequestId { get; set; }

    /// <summary>
    /// Indica si hay un identificador de solicitud que mostrar.
    /// </summary>
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
