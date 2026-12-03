using AplicacionWebVersionada.Data;
using AplicacionWebVersionada.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Base de datos
builder.Services.AddDbContext<AppDbContext>(opciones =>
    opciones.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.")));

// Autenticación y roles con ASP.NET Core Identity
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(opciones =>
    {
        opciones.User.RequireUniqueEmail = true;
        opciones.Password.RequiredLength = 8;
        opciones.Lockout.MaxFailedAccessAttempts = 5;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<IdentityErroresEspanol>()
    .AddDefaultTokenProviders();

// Todas las cookies llevan la marca Secure cuando la petición llega por HTTPS (también detrás del proxy,
// gracias a X-Forwarded-Proto). En local con HTTP se siguen enviando sin ella para poder desarrollar.
builder.Services.AddAntiforgery(opciones => opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
builder.Services.Configure<CookieTempDataProviderOptions>(opciones => opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    opciones.LoginPath = "/Cuenta/Login";
    opciones.LogoutPath = "/Cuenta/Logout";
    opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";
});

// Claves de Data Protection (cifran las cookies de sesión y los tokens CSRF). En un contenedor se guardan
// en el volumen de datos para que las sesiones sobrevivan a un reinicio; si no se configura, ASP.NET Core
// usa su ubicación por defecto.
var rutaClaves = builder.Configuration["DataProtection:RutaClaves"];
if (!string.IsNullOrWhiteSpace(rutaClaves))
{
    builder.Services.AddDataProtection()
        .SetApplicationName("AplicacionWebVersionada")
        .PersistKeysToFileSystem(new DirectoryInfo(rutaClaves));
}

// Comprobación de salud para la plataforma de despliegue: responde 200 si la base de datos está accesible.
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("base-de-datos");

// Modo demo: cuenta de ejemplo con documentos para quien visite la aplicación desplegada.
builder.Services.Configure<DemoOpciones>(builder.Configuration.GetSection(DemoOpciones.Seccion));

// Servicios de la aplicación
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IComparadorTextos, ComparadorTextos>();
builder.Services.AddScoped<IDocumentoService, DocumentoService>();

// MVC: todos los formularios POST validan el token antifalsificación (CSRF).
builder.Services.AddControllersWithViews(opciones =>
    opciones.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

await DbInicializador.InicializarAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Estado", "?codigo={0}");
// En un contenedor, el HTTPS lo termina la plataforma o el proxy (que avisa con X-Forwarded-Proto) y la app
// solo escucha HTTP; las imágenes oficiales de .NET definen DOTNET_RUNNING_IN_CONTAINER=true.
if (!builder.Configuration.GetValue<bool>("DOTNET_RUNNING_IN_CONTAINER"))
{
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapHealthChecks("/salud");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await app.RunAsync();
