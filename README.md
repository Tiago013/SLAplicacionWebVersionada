# Aplicación Web Versionada

Gestor de documentos con **historial de versiones**, hecho con **ASP.NET Core MVC (.NET 10)**. Cada vez que guardas un documento se crea una versión nueva con su autor, fecha y comentario, igual que un commit. Puedes comparar dos versiones línea a línea y restaurar cualquiera de ellas sin perder el historial.

> **Estado:** en desarrollo (`v0.3.0`). Consulta la [hoja de ruta](#hoja-de-ruta).

## Funcionalidades

- **Cuentas de usuario** con ASP.NET Core Identity: registro, inicio de sesión, bloqueo tras 5 intentos fallidos y rol de administrador.
- **Documentos privados:** cada usuario ve solo los suyos; un administrador ve todos.
- **Historial de versiones:** cada guardado crea una versión inmutable con autor, fecha y comentario opcional.
- **Comparación de versiones** línea a línea, al estilo de `git diff`, con un algoritmo propio basado en la subsecuencia común más larga (LCS).
- **Restauración segura:** restaurar una versión crea una versión nueva, sin reescribir el historial (como `git revert`).
- **Detección de ediciones simultáneas:** si alguien guarda mientras editas, no se pisan los cambios; se avisa al usuario.
- **Búsqueda** de documentos por título.

## Tecnologías

| Área | Herramientas |
|---|---|
| Backend | C# 14, .NET 10 (LTS), ASP.NET Core MVC |
| Datos | Entity Framework Core 10, SQLite, migraciones |
| Seguridad | ASP.NET Core Identity, roles, protección CSRF en todos los formularios |
| Frontend | Vistas Razor, Bootstrap 5, validación en cliente y servidor |
| Pruebas | xUnit v3, `WebApplicationFactory`, SQLite en memoria, `FakeTimeProvider`, Microsoft.Testing.Platform |
| Calidad | Analizadores de .NET, `.editorconfig`, avisos tratados como errores, logging estructurado |

## Arquitectura

```
AplicacionWebVersionada/
├── Controllers/   Controladores MVC finos: validan la entrada y delegan en los servicios
├── Services/      Lógica de negocio: documentos, versiones, permisos y comparador de textos
├── Data/          DbContext de EF Core, migraciones, inicialización y textos de Identity
├── Models/        Entidades del dominio (Documento, VersionDocumento)
├── ViewModels/    Modelos de los formularios y de las vistas, con sus validaciones
├── Views/         Vistas Razor
└── Program.cs     Registro de servicios y pipeline HTTP

AplicacionWebVersionada.Tests/
├── Unitarias/     Comparador de textos y servicio de documentos (SQLite en memoria)
└── Integracion/   La aplicación completa sobre HTTP con WebApplicationFactory
```

Decisiones de diseño destacadas:

- **Permisos en el servicio, no en el controlador.** Todas las consultas pasan por un filtro de documentos visibles. Si un usuario pide un documento ajeno, recibe un 404, para no revelar que existe.
- **Concurrencia optimista** con el número de versión: el formulario envía la versión de partida y el servicio rechaza el guardado si ya cambió. Un índice único `(DocumentoId, Numero)` cubre los guardados simultáneos exactos.
- **`TimeProvider` inyectado** para poder fijar la fecha en las pruebas.
- **Logging de alto rendimiento** con `[LoggerMessage]`, generado en compilación.

## Cómo ejecutarlo

Requisitos: [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/Tiago013/SLAplicacionWebVersionada.git
cd SLAplicacionWebVersionada
dotnet run --project AplicacionWebVersionada
```

Abre `http://localhost:5051` y crea una cuenta. La base de datos SQLite (`app.db`) se crea y migra sola al arrancar.

### Crear un administrador (opcional)

El administrador inicial se configura con *user secrets*, para que la contraseña nunca quede en el repositorio:

```bash
cd AplicacionWebVersionada
dotnet user-secrets set "AdminInicial:Email" "admin@ejemplo.com"
dotnet user-secrets set "AdminInicial:Password" "<una contraseña segura>"
```

Al arrancar, la aplicación crea esa cuenta, o la promueve si ya existe, con el rol `Admin`. En producción se usan las variables de entorno `AdminInicial__Email` y `AdminInicial__Password`.

## Pruebas

```bash
dotnet test
```

Hay 46 pruebas:

- **Unitarias del comparador:** casos límite (textos vacíos, finales de línea, numeración) y una propiedad general: el resultado reconstruye exactamente los dos textos.
- **Del servicio de documentos:** contra SQLite en memoria (no el proveedor *InMemory*), para cubrir de verdad el índice único, `LIKE` y las relaciones. Cubren los permisos entre usuarios, la concurrencia optimista (incluido el guardado simultáneo), la restauración y el borrado en cascada. El reloj se controla con `FakeTimeProvider`.
- **De integración:** levantan la aplicación completa y la usan como un navegador. Cubren la redirección al login, el 404 para documentos ajenos en todas las rutas, el rechazo de POST sin token CSRF, la protección contra *open redirect* en el login, la validación de formularios y el flujo completo crear → editar → comparar → restaurar.

Cobertura de líneas: **100 % en `Services/`** y 81 % en total (sin contar migraciones):

```bash
dotnet test -- --coverage --coverage-output-format cobertura --coverage-output cobertura.xml
```

### Migraciones

```bash
dotnet tool restore
dotnet ef migrations add <Nombre> --project AplicacionWebVersionada --output-dir Data/Migrations
```

> En Windows, si `git clone` falla con *Filename too long*, ejecuta antes `git config --global core.longpaths true`.

## Hoja de ruta

- [x] **Fase 0:** limpieza de la plantilla, migración a .NET 10, reglas de estilo y README
- [x] **Fase 1:** documentos con historial de versiones, comparación y restauración, autenticación con Identity
- [x] **Fase 2:** pruebas unitarias y de integración con xUnit
- [ ] **Fase 3:** versionado semántico, CHANGELOG y CI/CD con GitHub Actions
- [ ] **Fase 4:** Docker, despliegue y demo en línea

## Autor

Santiago Echeverri · [GitHub](https://github.com/Tiago013)
