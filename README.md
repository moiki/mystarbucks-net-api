# Starbucks API

API de ejemplo para un catálogo de Starbucks, construida con .NET 10 y Entity Framework Core 10 usando una arquitectura por capas.

## Stack

- .NET 10 / ASP.NET Core
- Entity Framework Core 10
- SQLite para desarrollo local
- Scalar + OpenAPI para documentación de la API
- Serilog para logging estructurado y coloreado en consola
- FluentValidation (validación de commands/queries en pipeline)
- CORS configurado por Options (`CorsOptions`) con orígenes explícitos
- PostgreSQL (Npgsql) preparado para el despliegue en Azure

## Estructura

```
src/
  Starbucks.Api/            API HTTP, configuración, arranque y manejo de errores HTTP
  Starbucks.Application/    Capa de aplicación (CQRS, DTOs, validators, behaviors, Result)
  Starbucks.Domain/         Entidades y reglas de dominio
  Starbucks.Persistence/    DbContext, configuraciones EF, migraciones y seed
core/                       Librerías internas (MediatOR, Mappy)
docs/                       Documentación operativa
```

## Requisitos

- .NET SDK 10.0.400 o superior (ver `global.json`)

## Configuración

La conexión de desarrollo vive en `src/Starbucks.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=starbucks.db"
  }
}
```

Para desarrollo se usa SQLite. El archivo `starbucks.db` se crea en el directorio desde el que se ejecuta la API y **no debe versionarse**.

`appsettings.json` no define conexión a propósito: en otros entornos se debe proporcionar `ConnectionStrings__DefaultConnection` como variable de entorno o secreto (en PostgreSQL será la cadena de Npgsql).

## CORS

La política CORS se configura por Options Pattern y se liga a la sección `Cors`:

```json
{
  "Cors": {
    "AllowedOrigins": [
      "https://frontend.example.com"
    ]
  }
}
```

- `Program.cs` registra la política con `AddCorsPolicy(configuration)` y la aplica con `UseCors(CorsOptions.PolicyName)` antes de `UseAuthorization()`.
- Los orígenes deben ser explícitos (sin `*`). La configuración se valida al arrancar (`ValidateOnStart`) y falla rápido si falta o es inválida.
- En desarrollo (`appsettings.Development.json`) se incluyen `http://localhost:3000` y `http://localhost:5173`.
- En otros entornos configura los orígenes por variables de entorno/secretos: `Cors__AllowedOrigins__0=https://...`, `Cors__AllowedOrigins__1=https://...`.
- Scalar corre en el mismo origen de la API (`http://localhost:5100`), por lo que no requiere entrada CORS.

## Frontend (Starbucks.Web)

Frontend de lectura en `src/Starbucks.Web` (React + TypeScript strict + Vite + Tailwind v4, pnpm). Consume la API real (sin mocks) y muestra la carta en inglés.

```bash
cd src/Starbucks.Web
cp .env.example .env.development   # VITE_API_URL=http://localhost:5100
pnpm install
pnpm dev
```

Regenerar tipos OpenAPI (con la API corriendo): `pnpm api:types`.

## Ejecutar la API

```bash
dotnet run --project src/Starbucks.Api
```

Para levantar API + frontend y abrir el navegador en el frontend (no en Scalar):

```bash
./runapp.sh
```

Al arrancar en `Development`:

1. Se aplican las migraciones pendientes (`MigrateAsync`).
2. Se ejecuta el seed idempotente.
3. La API queda disponible en `http://localhost:5100`.
4. Scalar se publica en `http://localhost:5100/scalar/v1`.

## Validación y manejo de errores

- Las requests se validan con **FluentValidation** mediante un `ValidationBehavior` en el pipeline de MediatR (Application). Los validators viven en `src/Starbucks.Application/Validators/` y se registran por ensamblado.
- Ante errores de validación se lanza `Starbucks.Application.Common.ValidationException` (contrato propio de Application, sin exponer FluentValidation a la Api) y `ValidationExceptionHandler` responde `400 ProblemDetails` con `errors` por campo.
- `GlobalExceptionHandler` es la última línea de defensa para excepciones inesperadas y responde `500 ProblemDetails` (mensaje genérico en producción; detalle + ambiente explícito en Development).
- Los fallos esperados de negocio se modelan con `Error/Result` en Application y se traducen a HTTP en Api (`ResultExtensions`).

## Logging

El logging usa **Serilog** con el sink de consola y el tema `AnsiConsoleTheme.Code`:

- Formato por línea: `[HH:mm:ss NIVEL] Categoría  mensaje`.
- Colores por nivel y por categoría; se desactivan automáticamente al redirigir la salida a un archivo.
- `UseSerilogRequestLogging()` emite **una** línea resumen por request HTTP en lugar del par `Request starting/finished`.
- Los niveles se configuran en `src/Starbucks.Api/appsettings.json` bajo la sección `Serilog`.

```json
"Serilog": {
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  }
}
```

Para ver el SQL generado por EF Core en desarrollo, cambia `Microsoft.EntityFrameworkCore.Database.Command` a `Information`. Para menos ruido, súbelo a `Warning` (valor por defecto).

La configuración se lee con `ReadFrom.Configuration`, por lo que se puede sobrescribir por entorno con variables de entorno (`Serilog__MinimumLevel__Default`, etc.) o con `appsettings.{Environment}.json`.

## Base de datos y migraciones

Comandos útiles:

```bash
# Crear una migración
dotnet ef migrations add NombreDeLaMigracion --project src/Starbucks.Persistence --output-dir Migrations

# Aplicar migraciones manualmente (también ejecuta el seed)
dotnet ef database update --project src/Starbucks.Persistence

# Revertir la última migración
dotnet ef migrations remove --project src/Starbucks.Persistence
```

El proyecto usa un `IDesignTimeDbContextFactory` (`StarbucksDbContextFactory`) para que las herramientas de EF no dependan de levantar la API. La connection string de diseño se toma de `ConnectionStrings__DefaultConnection`; si no existe, apunta al mismo SQLite de la API (`src/Starbucks.Api/starbucks.db`) para evitar bases de datos duplicadas.

El registro del `DbContext` vive en `Starbucks.Persistence/DependencyInjection.cs`:

- `AddPersistence(configuration)`: lee `ConnectionStrings:DefaultConnection`, registra `StarbucksDbContext` con SQLite y habilita el seed.
- `InitializePersistenceAsync()`: aplica migraciones pendientes y ejecuta el seed idempotente.

`Program.cs` solo invoca `builder.Services.AddPersistence(builder.Configuration)` y, en `Development`, `await app.Services.InitializePersistenceAsync()`.

## Seed

El seed es idempotente y vive en `src/Starbucks.Persistence/Seeding`:

- `SeedData/seed.json`: datos embebidos (categorías, ingredientes, coffees y relaciones).
- `SeedDataLoader.cs`: lee el recurso embebido una sola vez.
- `StarbucksSeeder.cs`: inserta únicamente los elementos que faltan, por `Id`.
- `StarbucksSeedingExtensions.cs`: registra `UseSeeding` / `UseAsyncSeeding`.

Reglas importantes:

- Los IDs del seed son fijos y determinísticos. No se compara por nombre porque los nombres se pueden editar.
- Se usa `IgnoreQueryFilters()` para no duplicar elementos con soft delete.
- Solo se insertan filas faltantes; el seed no sobrescribe datos existentes.
- La inserción se hace por lotes y dentro de una transacción.
- En desarrollo, el seed se ejecuta al arrancar la API porque `Program.cs` llama a `MigrateAsync`.
- En PostgreSQL/Azure el seed pasará a formar parte del pipeline de CI/CD. Ver [docs/postgres-migration.md](docs/postgres-migration.md).

## Soft delete

Las entidades heredan de `BaseEntity`, que usa `IsActive` como marca de borrado lógico:

- `StarbucksDbContext.SaveChanges` convierte los `Deleted` en `Modified` y pone `IsActive = false`.
- Cada configuración aplica un filtro global `HasQueryFilter(x => x.IsActive)`.

Para consultar registros eliminados lógicamente usa `IgnoreQueryFilters()`.

## Documentación

- [Migración a PostgreSQL y seed en CI/CD](docs/postgres-migration.md)
- [Guía para agentes de IA](AGENTS.md)
- [Estado del avance del proyecto](progress.md)
