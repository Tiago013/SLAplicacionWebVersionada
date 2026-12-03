using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AplicacionWebVersionada.Data;

/// <summary>Nombres de los roles de la aplicación.</summary>
public static class Roles
{
    /// <summary>Rol con acceso a los documentos de todos los usuarios.</summary>
    public const string Admin = "Admin";
}

/// <summary>
/// Prepara la base de datos al arrancar: aplica las migraciones pendientes, crea los roles,
/// los datos de la demo si está activada
/// y, si está configurado, crea el primer administrador.
/// </summary>
public static partial class DbInicializador
{
    /// <summary>
    /// Ejecuta la inicialización. El administrador inicial se lee de la configuración
    /// <c>AdminInicial:Email</c> y <c>AdminInicial:Password</c> (por ejemplo, con <c>dotnet user-secrets</c>
    /// o variables de entorno); la contraseña nunca se guarda en el repositorio.
    /// </summary>
    /// <param name="servicios">Proveedor de servicios de la aplicación.</param>
    /// <returns>Una tarea que termina cuando la base de datos está lista.</returns>
    public static async Task InicializarAsync(IServiceProvider servicios)
    {
        await using var scope = servicios.CreateAsyncScope();
        var proveedor = scope.ServiceProvider;
        var logger = proveedor.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DbInicializador));

        await proveedor.GetRequiredService<AppDbContext>().Database.MigrateAsync();

        var roles = proveedor.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(Roles.Admin))
        {
            await roles.CreateAsync(new IdentityRole(Roles.Admin));
        }

        var demo = proveedor.GetRequiredService<IOptions<DemoOpciones>>().Value;
        if (demo.Habilitada)
        {
            await DatosDemo.CrearAsync(
                proveedor.GetRequiredService<AppDbContext>(),
                proveedor.GetRequiredService<UserManager<IdentityUser>>(),
                demo,
                proveedor.GetRequiredService<TimeProvider>());
        }

        var configuracion = proveedor.GetRequiredService<IConfiguration>();
        var email = configuracion["AdminInicial:Email"];
        var password = configuracion["AdminInicial:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var usuarios = proveedor.GetRequiredService<UserManager<IdentityUser>>();
        var admin = await usuarios.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var creado = await usuarios.CreateAsync(admin, password);
            if (!creado.Succeeded)
            {
                Log.AdminNoCreado(logger, string.Join("; ", creado.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await usuarios.IsInRoleAsync(admin, Roles.Admin))
        {
            await usuarios.AddToRoleAsync(admin, Roles.Admin);
            Log.AdminAsignado(logger, email);
        }
    }

    private static partial class Log
    {
        [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo crear el administrador inicial: {Errores}")]
        public static partial void AdminNoCreado(ILogger logger, string errores);

        [LoggerMessage(Level = LogLevel.Information, Message = "Rol de administrador asignado a {Email}")]
        public static partial void AdminAsignado(ILogger logger, string email);
    }
}
