using System.ComponentModel.DataAnnotations;

namespace AplicacionWebVersionada.ViewModels;

/// <summary>Datos del formulario de inicio de sesión.</summary>
public class LoginViewModel
{
    /// <summary>Correo del usuario.</summary>
    [Required(ErrorMessage = "Escribe tu correo.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contraseña.</summary>
    [Required(ErrorMessage = "Escribe tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Mantener la sesión iniciada al cerrar el navegador.</summary>
    [Display(Name = "Recordarme")]
    public bool Recordarme { get; set; }
}

/// <summary>Datos del formulario de registro.</summary>
public class RegistroViewModel
{
    /// <summary>Correo del usuario; también es su nombre de usuario.</summary>
    [Required(ErrorMessage = "Escribe tu correo.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contraseña nueva.</summary>
    [Required(ErrorMessage = "Escribe una contraseña.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Repetición de la contraseña.</summary>
    [Required(ErrorMessage = "Repite la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmarPassword { get; set; } = string.Empty;
}
