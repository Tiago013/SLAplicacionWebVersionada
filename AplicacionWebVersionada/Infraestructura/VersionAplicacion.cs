using System.Reflection;

namespace AplicacionWebVersionada.Infraestructura;

/// <summary>
/// Versión de la aplicación, tomada del ensamblado. Se define en <c>&lt;Version&gt;</c> del .csproj
/// y la release de GitHub comprueba que coincida con la etiqueta.
/// </summary>
public static class VersionAplicacion
{
    /// <summary>
    /// Versión SemVer sin metadatos de compilación; por ejemplo, <c>0.4.0</c>
    /// en lugar de <c>0.4.0+3f2a1c9…</c>, que añade el SDK con el commit.
    /// </summary>
    public static string Actual { get; } = Leer(typeof(VersionAplicacion).Assembly);

    /// <summary>Lee la versión informativa de un ensamblado y quita los metadatos de compilación.</summary>
    /// <param name="ensamblado">Ensamblado del que se lee la versión.</param>
    /// <returns>La versión SemVer, o <c>0.0.0</c> si el ensamblado no la declara.</returns>
    public static string Leer(Assembly ensamblado)
    {
        ArgumentNullException.ThrowIfNull(ensamblado);
        var informativa = ensamblado.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(informativa))
        {
            return "0.0.0";
        }

        var mas = informativa.IndexOf('+', StringComparison.Ordinal);
        return mas >= 0 ? informativa[..mas] : informativa;
    }
}
