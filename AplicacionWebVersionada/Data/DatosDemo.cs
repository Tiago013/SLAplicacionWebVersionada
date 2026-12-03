using AplicacionWebVersionada.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AplicacionWebVersionada.Data;

/// <summary>
/// Opciones del modo demo (sección <c>Demo</c> de la configuración).
/// </summary>
public class DemoOpciones
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "Demo";

    /// <summary>
    /// Activa la cuenta de demostración: aparece un botón en el inicio de sesión que entra sin contraseña
    /// en una cuenta con documentos de ejemplo. Pensado para la versión pública de la aplicación.
    /// </summary>
    public bool Habilitada { get; set; }

    /// <summary>Correo de la cuenta de demostración.</summary>
    public string Email { get; set; } = "demo@aplicacion-versionada.example";
}

/// <summary>
/// Crea la cuenta de demostración y sus documentos de ejemplo, con un historial de varias versiones
/// repartidas en los últimos días para que se puedan ver el historial, la comparación y la restauración.
/// </summary>
public static class DatosDemo
{
    /// <summary>
    /// Crea la cuenta de demostración si no existe y le añade los documentos de ejemplo si no tiene ninguno.
    /// La cuenta no tiene contraseña: solo se entra con el botón de la demo.
    /// </summary>
    /// <param name="db">Contexto de base de datos.</param>
    /// <param name="usuarios">Gestor de usuarios de Identity.</param>
    /// <param name="opciones">Opciones del modo demo.</param>
    /// <param name="reloj">Fuente de la fecha actual.</param>
    /// <returns>Una tarea que termina cuando los datos están creados.</returns>
    public static async Task CrearAsync(AppDbContext db, UserManager<IdentityUser> usuarios, DemoOpciones opciones, TimeProvider reloj)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(usuarios);
        ArgumentNullException.ThrowIfNull(opciones);
        ArgumentNullException.ThrowIfNull(reloj);

        var usuario = await usuarios.FindByEmailAsync(opciones.Email);
        if (usuario is null)
        {
            usuario = new IdentityUser { UserName = opciones.Email, Email = opciones.Email, EmailConfirmed = true };
            var resultado = await usuarios.CreateAsync(usuario);
            if (!resultado.Succeeded)
            {
                throw new InvalidOperationException(
                    "No se pudo crear la cuenta de demostración: " + string.Join("; ", resultado.Errors.Select(e => e.Description)));
            }
        }

        if (await db.Documentos.AnyAsync(d => d.PropietarioId == usuario.Id))
        {
            return;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        db.Documentos.Add(Documento(usuario.Id, ahora,
            ("Plan de estudio semanal", "Versión inicial", 6,
                "Lunes: C# y .NET\nMartes: SQL\nMiércoles: Git\nJueves: pruebas\nViernes: repaso"),
            ("Plan de estudio semanal", "Añado Entity Framework y Docker", 4,
                "Lunes: C# y .NET\nMartes: SQL y Entity Framework Core\nMiércoles: Git y GitHub Actions\nJueves: pruebas con xUnit\nViernes: Docker"),
            ("Plan de estudio semanal", "Reservo el fin de semana para el proyecto", 1,
                "Lunes: C# y .NET\nMartes: SQL y Entity Framework Core\nMiércoles: Git y GitHub Actions\nJueves: pruebas con xUnit\nViernes: Docker\nSábado: proyecto del portafolio")));

        db.Documentos.Add(Documento(usuario.Id, ahora,
            ("Acta de la reunión", "Versión inicial", 3,
                "Asistentes: Ana, Luis\nTemas:\n- Revisar el backlog\n- Fecha de entrega: viernes"),
            ("Acta de reunión del equipo", "Corrijo la fecha y añado acuerdos", 2,
                "Asistentes: Ana, Luis, Marta\nTemas:\n- Revisar el backlog\n- Fecha de entrega: lunes\nAcuerdos:\n- Luis prepara la demo\n- Marta revisa las pruebas")));

        db.Documentos.Add(Documento(usuario.Id, ahora,
            ("Ideas para el blog", "Versión inicial", 0,
                "- Cómo funciona un diff línea a línea\n- Concurrencia optimista en Entity Framework Core\n- Releases automáticas con GitHub Actions")));

        await db.SaveChangesAsync();
    }

    private static Documento Documento(string propietarioId, DateTime ahora, params (string Titulo, string Comentario, int HaceDias, string Contenido)[] versiones)
    {
        var ultima = versiones[^1];
        var documento = new Documento
        {
            Titulo = ultima.Titulo,
            Contenido = ultima.Contenido,
            NumeroVersion = versiones.Length,
            PropietarioId = propietarioId,
            FechaCreacion = ahora.AddDays(-versiones[0].HaceDias),
            FechaModificacion = ahora.AddDays(-ultima.HaceDias),
        };

        for (var i = 0; i < versiones.Length; i++)
        {
            documento.Versiones.Add(new VersionDocumento
            {
                Numero = i + 1,
                Titulo = versiones[i].Titulo,
                Contenido = versiones[i].Contenido,
                ComentarioCambio = versiones[i].Comentario,
                AutorId = propietarioId,
                Fecha = ahora.AddDays(-versiones[i].HaceDias),
            });
        }

        return documento;
    }
}
