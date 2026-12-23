# AGENTS.md

Guía de contexto para agentes de IA que trabajen en este repositorio.

## Objetivo del proyecto

API de catálogo Starbucks construida con .NET 10, ASP.NET Core y EF Core 10, organizada por capas.

## Comandos

```bash
# Compilar toda la solución
dotnet build Starbucks.slnx

# Ejecutar la API (aplica migraciones y seed en Development)
dotnet run --project src/Starbucks.Api

# Migraciones
dotnet ef migrations add <Nombre> --project src/Starbucks.Persistence --output-dir Migrations
dotnet ef database update --project src/Starbucks.Persistence
dotnet ef migrations remove --project src/Starbucks.Persistence
```

No hay proyecto de tests todavía. Si se agrega, usar `dotnet test` y actualizar este documento.

## Arquitectura

- `Starbucks.Domain`: entidades y reglas de dominio. No debe depender de EF Core.
- `Starbucks.Persistence`: `StarbucksDbContext`, configuraciones Fluent API, migraciones y seed.
- `Starbucks.Application`: capa de aplicación.
- `Starbucks.Api`: composición, configuración y endpoints.

Referencias:

```
Api -> Application -> Persistence -> Domain
```

Respetar la dirección de dependencias. El dominio no debe referenciar persistencia ni ASP.NET Core.

## Reglas de EF Core

- Toda la configuración de EF Core y su arranque (registro del `DbContext`, migraciones y seed) se exponen desde `Starbucks.Persistence` mediante `AddPersistence` e `InitializePersistenceAsync`. `Program.cs` no debe registrar el `DbContext` ni llamar a `MigrateAsync` directamente.
- Toda configuración de entidad va en `src/Starbucks.Persistence/Configuration` como `IEntityTypeConfiguration<T>`.
- `StarbucksDbContext.OnModelCreating` aplica todas las configuraciones con `ApplyConfigurationsFromAssembly`.
- Mantener los nombres de tabla y columnas existentes salvo que el cambio sea intencional.
- Agregar índices y constraints en la configuración, no en SQL manual.
- Las migraciones se generan con `dotnet ef`; no escribirlas a mano salvo casos justificados.

## Soft delete y filtros globales

- `BaseEntity.IsActive` es la marca de borrado lógico.
- Cada entidad con `BaseEntity` debe tener `HasQueryFilter(x => x.IsActive)` en su configuración.
- `StarbucksDbContext` intercepta `SaveChanges` y `SaveChangesAsync` para convertir deletes físicos en `IsActive = false`.
- No hacer `Remove` esperando un borrado físico.
- Si una consulta necesita incluir eliminados, usar `IgnoreQueryFilters()` de forma explícita y justificada.

## Many-to-many Coffee <-> Ingredient

- La relación usa la entidad de unión explícita `CoffeeIngredient` (`CoffeeId`, `IngredientId`).
- Las navegaciones de dominio son `Coffee.Ingredients` e `Ingredient.Coffees`.
- La configuración vive en `CoffeeConfiguration`.
- `CoffeeIngredient` no hereda de `BaseEntity` a propósito: es una tabla de enlace sin soft delete.

## Seed

- El seed es idempotente y se ejecuta al migrar/crear la base de datos.
- Datos en `Seeding/SeedData/seed.json` (recurso embebido).
- Los IDs son fijos y determinísticos. No cambiar IDs existentes sin una estrategia de migración de datos.
- Verificar existencia por `Id` con `IgnoreQueryFilters()`.
- No sobrescribir filas existentes; insertar solo lo que falta.
- Insertar en orden: categorías, ingredientes, coffees, `CoffeeIngredients`.
- Mantener la inserción por lotes para seeds grandes.
- En Development, `Program.cs` ejecuta `MigrateAsync` al arrancar y eso dispara el seed.
- En PostgreSQL/Azure, el seed debe ejecutarse en CI/CD, no en el arranque de la app. Ver `docs/postgres-migration.md`.

## Configuración

- Connection strings se resuelven con Options Pattern (`Starbucks.Persistence.Options.ConnectionStringsOptions`, sección `ConnectionStrings`) dentro de `AddPersistence`. Precedencia: `ConnectionStrings:PostgresDb` (user secrets/env) > `ConnectionStrings:DefaultConnection` (fallback local, p. ej. SQLite).
- Configuración de entorno en `appsettings.json` / `appsettings.Development.json`, user secrets o variables de entorno (`ConnectionStrings__PostgresDb`, `ConnectionStrings__DefaultConnection`).
- El logging usa Serilog (`builder.Host.UseSerilog`) y se configura en la sección `Serilog` de `appsettings.json`. No agregues sinks ni formatters alternativos sin necesidad.
- CORS se configura con Options Pattern: `Options/CorsOptions.cs` (sección `Cors`) + `Infrastructure/CorsDependencyInjection.cs` (`AddCorsPolicy`). Los orígenes vienen solo de configuración/variables de entorno (`Cors__AllowedOrigins__*`); no hardcodear orígenes ni usar `*`. `UseCors(CorsOptions.PolicyName)` va después de `UseExceptionHandler()` y antes de `UseAuthorization()`.
- Para inspeccionar SQL de EF Core en desarrollo, cambia `Microsoft.EntityFrameworkCore.Database.Command` a `Information`; el valor por defecto es `Warning` para evitar ruido.
- No versionar archivos `*.db`.
- No hardcodear secretos ni connection strings de producción.

## Estilo de código

- Namespaces con file-scoped (`namespace X;`).
- `Nullable` e `ImplicitUsings` habilitados.
- Usar `required` para propiedades obligatorias cuando aporte seguridad.
- Mantener el estilo y los patrones existentes antes de introducir abstracciones nuevas.
- Evitar cambios no relacionados con la tarea.

## Documentación

- Mantener `README.md` actualizado si cambian comandos, configuración o flujo de base de datos.
- Los instructivos operativos van en `docs/`.
- Si cambia el flujo de seed o migraciones, actualizar `docs/postgres-migration.md` y este archivo.
