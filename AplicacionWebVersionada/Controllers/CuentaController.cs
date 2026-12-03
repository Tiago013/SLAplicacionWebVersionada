using AplicacionWebVersionada.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AplicacionWebVersionada.Controllers;

/// <summary>
/// Registro, inicio y cierre de sesión con ASP.NET Core Identity.
/// </summary>
/// <param name="usuarios">Gestor de usuarios de Identity.</param>
/// <param name="sesion">Gestor de inicio de sesión de Identity.</param>
public class CuentaController(UserManager<IdentityUser> usuarios, SignInManager<IdentityUser> sesion) : Controller
{
    /// <summary>Muestra el formulario de inicio de sesión.</summary>
    /// <param name="returnUrl">Página a la que volver después de iniciar sesión.</param>
    /// <returns>La vista del formulario.</returns>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    /// <summary>Inicia sesión con correo y contraseña.</summary>
    /// <param name="modelo">Datos del formulario.</param>
    /// <param name="returnUrl">Página a la que volver; solo se aceptan rutas locales.</param>
    /// <returns>Una redirección si el inicio de sesión fue correcto, o el formulario con el error.</returns>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel modelo, string? returnUrl = null)
    {
        ArgumentNullException.ThrowIfNull(modelo);
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var resultado = await sesion.PasswordSignInAsync(modelo.Email, modelo.Password, modelo.Recordarme, lockoutOnFailure: true);
        if (resultado.Succeeded)
        {
            return VolverA(returnUrl);
        }

        ModelState.AddModelError(string.Empty, resultado.IsLockedOut
            ? "La cuenta está bloqueada temporalmente por demasiados intentos fallidos. Inténtalo más tarde."
            : "El correo o la contraseña no son correctos.");
        return View(modelo);
    }

    /// <summary>Muestra el formulario de registro.</summary>
    /// <returns>La vista del formulario.</returns>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Registro() => View();

    /// <summary>Crea una cuenta nueva e inicia sesión con ella.</summary>
    /// <param name="modelo">Datos del formulario.</param>
    /// <returns>Una redirección a los documentos, o el formulario con los errores.</returns>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Registro(RegistroViewModel modelo)
    {
        ArgumentNullException.ThrowIfNull(modelo);
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var usuario = new IdentityUser { UserName = modelo.Email, Email = modelo.Email };
        var resultado = await usuarios.CreateAsync(usuario, modelo.Password);
        if (!resultado.Succeeded)
        {
            foreach (var error in resultado.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(modelo);
        }

        await sesion.SignInAsync(usuario, isPersistent: false);
        return RedirectToAction(nameof(DocumentosController.Index), "Documentos");
    }

    /// <summary>Cierra la sesión.</summary>
    /// <returns>Una redirección a la página de inicio.</returns>
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await sesion.SignOutAsync();
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    /// <summary>Página que se muestra cuando el usuario no tiene permiso para una acción.</summary>
    /// <returns>La vista de acceso denegado.</returns>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccesoDenegado() => View();

    private IActionResult VolverA(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(DocumentosController.Index), "Documentos");
}
