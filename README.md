# Aplicación Web Versionada

Aplicación web con **ASP.NET Core MVC (.NET 10)** que sirve como proyecto de portafolio para practicar un flujo de trabajo profesional: control de versiones con Git, versionado semántico, pruebas automatizadas e integración continua.

> **Estado:** en desarrollo (`v0.1.0`). Por ahora la aplicación tiene la estructura base (inicio, privacidad y página de error). La funcionalidad propia se añadirá según la [hoja de ruta](#hoja-de-ruta).

## Tecnologías

- C# / .NET 10 (LTS)
- ASP.NET Core MVC con vistas Razor
- Bootstrap 5

## Requisitos

- [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0)

## Cómo ejecutarlo

```bash
git clone https://github.com/Tiago013/SLAplicacionWebVersionada.git
cd SLAplicacionWebVersionada
dotnet run --project AplicacionWebVersionada
```

La aplicación queda disponible en `http://localhost:5051` (perfil `http`) o en `https://localhost:7026` (perfil `https`, con `dotnet run --project AplicacionWebVersionada --launch-profile https`).

> En Windows, si `git clone` falla con *Filename too long*, ejecuta antes `git config --global core.longpaths true`.

## Estructura

```
AplicacionWebVersionada/
├── Controllers/     Controladores MVC
├── Models/          Modelos de vista
├── Views/           Vistas Razor y layout compartido
├── wwwroot/         Archivos estáticos (CSS, JS, librerías)
└── Program.cs       Configuración de servicios y del pipeline HTTP
```

## Calidad del código

- Los avisos del compilador se tratan como errores (`TreatWarningsAsErrors`).
- Las reglas de estilo de `.editorconfig` se verifican durante el build.
- Todos los miembros públicos tienen comentarios de documentación XML.

## Hoja de ruta

- [x] **Fase 0:** limpieza de la plantilla, migración a .NET 10, reglas de estilo y README
- [ ] **Fase 1:** funcionalidad propia (dominio, Entity Framework Core, autenticación)
- [ ] **Fase 2:** pruebas unitarias y de integración con xUnit
- [ ] **Fase 3:** versionado semántico, CHANGELOG y CI/CD con GitHub Actions
- [ ] **Fase 4:** Docker, despliegue y demo en línea

## Autor

Santiago Echeverri · [GitHub](https://github.com/Tiago013)
