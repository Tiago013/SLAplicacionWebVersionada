# Changelog

Todos los cambios relevantes del proyecto se documentan en este archivo.

El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y el proyecto usa [versionado semántico](https://semver.org/lang/es/).

## [Sin publicar]

## [1.0.1] - 2026-12-02

### Seguridad

- Las cookies de antifalsificación (CSRF) y de mensajes temporales también llevan la marca `Secure` cuando la petición llega por HTTPS, como ya hacía la cookie de sesión.

### Documentación

- Enlace a la demo en línea en Render.

## [1.0.0] - 2026-12-02

Primera versión estable: la aplicación está lista para desplegarse y mostrarse.

### Añadido

- Imagen Docker multi-etapa: usuario sin privilegios, puerto 8080, base SQLite y claves de Data Protection en un volumen (`/app/data`).
- `docker-compose.yml` para ejecutar la aplicación en local con un solo comando.
- Endpoint de salud `/salud`, que comprueba la conexión con la base de datos.
- Modo demo (`Demo__Habilitada=true`): botón «Probar con la cuenta demo», que entra sin contraseña en una cuenta con documentos de ejemplo y su historial.
- Blueprint de Render (`render.yaml`) para desplegar con el plan gratuito, con redespliegue cuando el CI pasa.
- La release publica la imagen en GitHub Container Registry (`ghcr.io/tiago013/slaplicacionwebversionada`).
- El CI construye la imagen y comprueba que el contenedor responde en `/salud`.
- Licencia MIT y capturas de pantalla en el README.

### Cambiado

- Dentro de un contenedor no se redirige a HTTPS: lo termina la plataforma o el proxy, y la app respeta `X-Forwarded-Proto`.
- Las consultas SQL de EF Core ya no se registran a nivel Information.
- `actions/upload-artifact` actualizado a v6 (Node.js 24).

## [0.4.0] - 2026-12-02

### Añadido

- Integración continua con GitHub Actions: en cada push y pull request se comprueban el formato y el estilo, se compila con los avisos tratados como errores y se ejecutan las pruebas con cobertura.
- Umbral de cobertura: el CI falla si la cobertura de líneas de `Services/` baja del 90 %. El resumen por carpeta aparece en cada ejecución.
- Publicación automática de releases al subir una etiqueta `vX.Y.Z`. Comprueba que la etiqueta coincida con la versión del proyecto, toma las notas de este CHANGELOG y adjunta la aplicación compilada.
- Versión de la aplicación visible en el pie de página.
- Archivos `packages.lock.json` para restauraciones reproducibles.
- Dependabot para mantener actualizados los paquetes NuGet y las GitHub Actions.
- Plantilla de pull request.

## [0.3.0] - 2026-12-02

### Añadido

- Proyecto de pruebas con xUnit v3 y Microsoft.Testing.Platform (46 pruebas).
- Pruebas unitarias del comparador de textos y del servicio de documentos, ejecutadas contra SQLite en memoria.
- Pruebas de integración con `WebApplicationFactory`: autenticación, permisos, protección CSRF, *open redirect*, validación y el flujo completo de versiones.
- Medición de cobertura con Microsoft.Testing.Extensions.CodeCoverage.

## [0.2.0] - 2026-12-02

### Añadido

- Documentos con historial de versiones inmutables, con autor, fecha y comentario.
- Comparación de versiones línea a línea, con un algoritmo LCS propio.
- Restauración de versiones sin reescribir el historial.
- Detección de ediciones simultáneas (concurrencia optimista).
- Cuentas de usuario con ASP.NET Core Identity, rol de administrador y bloqueo por intentos fallidos.
- Búsqueda de documentos por título.
- Persistencia con Entity Framework Core y SQLite, con migraciones automáticas al arrancar.
- Páginas de error propias y fechas en la hora local del navegador.

### Seguridad

- Protección CSRF global en los formularios.
- Redirecciones tras el login limitadas a rutas locales.

## [0.1.0] - 2026-12-02

### Cambiado

- Migración de .NET 9 a .NET 10 (LTS).
- Textos de la plantilla reemplazados y traducidos al español.
- Avisos del compilador tratados como errores, documentación XML obligatoria y reglas de estilo en `.editorconfig`.

### Añadido

- README con instrucciones de ejecución y hoja de ruta.

[Sin publicar]: https://github.com/Tiago013/SLAplicacionWebVersionada/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/Tiago013/SLAplicacionWebVersionada/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/Tiago013/SLAplicacionWebVersionada/compare/v0.4.0...v1.0.0
[0.4.0]: https://github.com/Tiago013/SLAplicacionWebVersionada/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/Tiago013/SLAplicacionWebVersionada/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/Tiago013/SLAplicacionWebVersionada/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/Tiago013/SLAplicacionWebVersionada/releases/tag/v0.1.0
