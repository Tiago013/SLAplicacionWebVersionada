using System.Security.Claims;
using AplicacionWebVersionada.Data;
using AplicacionWebVersionada.Services;
using AplicacionWebVersionada.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AplicacionWebVersionada.Controllers;

/// <summary>
/// Gestión de documentos: listado, creación, edición, historial, comparación y restauración de versiones.
/// Solo para usuarios con sesión iniciada; la lógica y los permisos están en <see cref="IDocumentoService"/>.
/// </summary>
/// <param name="documentos">Servicio de documentos.</param>
/// <param name="comparador">Comparador de textos línea a línea.</param>
[Authorize]
public class DocumentosController(IDocumentoService documentos, IComparadorTextos comparador) : Controller
{
    private const string ClaveMensaje = "Mensaje";

    /// <summary>Lista los documentos del usuario (todos, si es administrador).</summary>
    /// <param name="busqueda">Texto opcional para filtrar por título.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La vista del listado.</returns>
    [HttpGet]
    public async Task<IActionResult> Index(string? busqueda, CancellationToken cancellationToken)
    {
        var usuario = UsuarioActual();
        var lista = await documentos.ListarAsync(usuario, busqueda, cancellationToken);
        return View(new ListadoDocumentosViewModel(lista, busqueda, usuario.EsAdmin));
    }

    /// <summary>Muestra la versión actual de un documento.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La vista del documento, o 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Detalles(int id, CancellationToken cancellationToken)
    {
        var documento = await documentos.ObtenerAsync(id, UsuarioActual(), cancellationToken);
        return documento is null ? NotFound() : View(documento);
    }

    /// <summary>Muestra el formulario para crear un documento.</summary>
    /// <returns>La vista del formulario.</returns>
    [HttpGet]
    public IActionResult Crear() => View(new DocumentoFormularioViewModel());

    /// <summary>Crea un documento con su versión 1.</summary>
    /// <param name="modelo">Datos del formulario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Una redirección al documento creado, o el formulario con los errores.</returns>
    [HttpPost]
    public async Task<IActionResult> Crear(DocumentoFormularioViewModel modelo, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(modelo);
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var documento = await documentos.CrearAsync(
            new CambioDocumento(modelo.Titulo, modelo.Contenido, modelo.ComentarioCambio), UsuarioActual(), cancellationToken);

        TempData[ClaveMensaje] = "Documento creado (versión 1).";
        return RedirectToAction(nameof(Detalles), new { id = documento.Id });
    }

    /// <summary>Muestra el formulario de edición con la versión actual.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La vista del formulario, o 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken cancellationToken)
    {
        var documento = await documentos.ObtenerAsync(id, UsuarioActual(), cancellationToken);
        if (documento is null)
        {
            return NotFound();
        }

        return View(new DocumentoFormularioViewModel
        {
            Id = documento.Id,
            VersionBase = documento.NumeroVersion,
            Titulo = documento.Titulo,
            Contenido = documento.Contenido,
        });
    }

    /// <summary>Guarda los cambios como una versión nueva.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="modelo">Datos del formulario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Una redirección al documento, o el formulario con los errores o el aviso de conflicto.</returns>
    [HttpPost]
    public async Task<IActionResult> Editar(int id, DocumentoFormularioViewModel modelo, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(modelo);
        modelo.Id = id;
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var resultado = await documentos.EditarAsync(
            id, modelo.VersionBase, new CambioDocumento(modelo.Titulo, modelo.Contenido, modelo.ComentarioCambio), UsuarioActual(), cancellationToken);

        switch (resultado.Estado)
        {
            case EstadoEdicion.NoEncontrado:
                return NotFound();
            case EstadoEdicion.Conflicto:
                // Se conserva el texto del usuario y se apunta a la versión actual: si vuelve a guardar,
                // lo hace sabiendo que reemplaza la versión que otra persona acaba de crear.
                ModelState.Remove(nameof(modelo.VersionBase));
                modelo.VersionBase = resultado.NumeroVersion;
                ModelState.AddModelError(string.Empty,
                    $"Alguien guardó la versión {resultado.NumeroVersion} mientras editabas. " +
                    "Revisa el historial antes de continuar: si guardas de nuevo, tus cambios crearán una versión nueva a partir de ella.");
                return View(modelo);
            case EstadoEdicion.SinCambios:
                TempData[ClaveMensaje] = "No había cambios que guardar.";
                break;
            default:
                TempData[ClaveMensaje] = $"Cambios guardados como versión {resultado.NumeroVersion}.";
                break;
        }

        return RedirectToAction(nameof(Detalles), new { id });
    }

    /// <summary>Muestra el historial de versiones.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La vista del historial, o 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Historial(int id, CancellationToken cancellationToken)
    {
        var usuario = UsuarioActual();
        var documento = await documentos.ObtenerAsync(id, usuario, cancellationToken);
        var versiones = await documentos.ObtenerHistorialAsync(id, usuario, cancellationToken);
        return documento is null || versiones is null ? NotFound() : View(new HistorialViewModel(documento, versiones));
    }

    /// <summary>Muestra una versión concreta.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="numero">Número de versión.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La vista de la versión, o 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Version(int id, int numero, CancellationToken cancellationToken)
    {
        var usuario = UsuarioActual();
        var documento = await documentos.ObtenerAsync(id, usuario, cancellationToken);
        var version = await documentos.ObtenerVersionAsync(id, numero, usuario, cancellationToken);
        return documento is null || version is null ? NotFound() : View(new VersionViewModel(documento, version));
    }

    /// <summary>Compara dos versiones línea a línea.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="desde">Versión de partida.</param>
    /// <param name="hasta">Versión de llegada.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La vista con las diferencias, o 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Comparar(int id, int desde, int hasta, CancellationToken cancellationToken)
    {
        var usuario = UsuarioActual();
        var documento = await documentos.ObtenerAsync(id, usuario, cancellationToken);
        var anterior = await documentos.ObtenerVersionAsync(id, desde, usuario, cancellationToken);
        var nueva = await documentos.ObtenerVersionAsync(id, hasta, usuario, cancellationToken);
        if (documento is null || anterior is null || nueva is null)
        {
            return NotFound();
        }

        var lineas = comparador.Comparar(anterior.Contenido, nueva.Contenido);
        return View(new ComparacionViewModel(documento, anterior, nueva, lineas));
    }

    /// <summary>Restaura una versión anterior como versión nueva.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="numero">Número de la versión que se restaura.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Una redirección al documento, o 404.</returns>
    [HttpPost]
    public async Task<IActionResult> Restaurar(int id, int numero, CancellationToken cancellationToken)
    {
        var resultado = await documentos.RestaurarAsync(id, numero, UsuarioActual(), cancellationToken);
        switch (resultado.Estado)
        {
            case EstadoEdicion.NoEncontrado:
                return NotFound();
            case EstadoEdicion.SinCambios:
                TempData[ClaveMensaje] = $"La versión {numero} ya coincide con la versión actual.";
                break;
            case EstadoEdicion.Conflicto:
                TempData[ClaveMensaje] = "El documento cambió mientras se restauraba. Inténtalo de nuevo.";
                break;
            default:
                TempData[ClaveMensaje] = $"Versión {numero} restaurada como versión {resultado.NumeroVersion}.";
                break;
        }

        return RedirectToAction(nameof(Detalles), new { id });
    }

    /// <summary>Pide confirmación antes de eliminar un documento.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>La vista de confirmación, o 404.</returns>
    [HttpGet]
    public async Task<IActionResult> Eliminar(int id, CancellationToken cancellationToken)
    {
        var documento = await documentos.ObtenerAsync(id, UsuarioActual(), cancellationToken);
        return documento is null ? NotFound() : View(documento);
    }

    /// <summary>Elimina el documento con todo su historial.</summary>
    /// <param name="id">Identificador del documento.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Una redirección al listado, o 404.</returns>
    [HttpPost]
    [ActionName(nameof(Eliminar))]
    public async Task<IActionResult> ConfirmarEliminar(int id, CancellationToken cancellationToken)
    {
        if (!await documentos.EliminarAsync(id, UsuarioActual(), cancellationToken))
        {
            return NotFound();
        }

        TempData[ClaveMensaje] = "Documento eliminado.";
        return RedirectToAction(nameof(Index));
    }

    private UsuarioActual UsuarioActual() =>
        new(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Usuario sin identificador."),
            User.IsInRole(Roles.Admin));
}
