using System.Diagnostics;
using AplicacionWebVersionada.Models;
using Microsoft.AspNetCore.Mvc;

namespace AplicacionWebVersionada.Controllers;

/// <summary>
/// Controlador de las páginas generales del sitio: inicio, privacidad y error.
/// </summary>
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    /// <summary>
    /// Crea el controlador con el logger que inyecta el contenedor de dependencias.
    /// </summary>
    /// <param name="logger">Logger usado para registrar los errores atendidos por <see cref="Error"/>.</param>
    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Muestra la página de inicio.
    /// </summary>
    /// <returns>La vista <c>Home/Index</c>.</returns>
    public IActionResult Index()
    {
        return View();
    }

    /// <summary>
    /// Muestra la política de privacidad del sitio.
    /// </summary>
    /// <returns>La vista <c>Home/Privacy</c>.</returns>
    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>
    /// Página a la que redirige el manejador global de excepciones fuera de desarrollo.
    /// La respuesta no se guarda en caché para no servir un error antiguo.
    /// </summary>
    /// <returns>La vista <c>Shared/Error</c> con el identificador de la solicitud que falló.</returns>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        _logger.LogError("Se mostró la página de error para la solicitud {RequestId}", requestId);

        return View(new ErrorViewModel { RequestId = requestId });
    }

    /// <summary>
    /// Página para respuestas de error sin contenido (por ejemplo, 404), mostrada por
    /// <c>UseStatusCodePagesWithReExecute</c>.
    /// </summary>
    /// <param name="codigo">Código de estado HTTP.</param>
    /// <returns>La vista <c>Home/Estado</c> con el código recibido.</returns>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Estado(int codigo)
    {
        Response.StatusCode = codigo;
        return View(codigo);
    }
}
