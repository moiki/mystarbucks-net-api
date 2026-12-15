# Progress — Starbucks API

> Última actualización: 2026-12-14
> Estado: capa de persistencia completa y validada. Sin tests automatizados todavía.

## Objetivo

API de catálogo Starbucks con .NET 10 + ASP.NET Core + EF Core 10, por capas.
Persistencia sobre SQLite en desarrollo, preparada para PostgreSQL/Azure con
migraciones y seed ejecutados desde CI/CD.

## Stack y versiones

- .NET SDK 10.0.400 (`global.json`), target `net10.0`.
- EF Core 10.0.15 · EF Core Sqlite 10.0.10 · Npgsql.EFCore.PostgreSQL 10.0.4.
- Serilog.AspNetCore 10.0.0 (evita `System.Text.Json 11.0.0`, con CVE).
- Scalar.AspNetCore 3.4.4 + Microsoft.AspNetCore.OpenApi 10.0.16.

## Arquitectura

```
Api -> Application -> Persistence -> Domain
```

- `Starbucks.Domain`: entidades (`BaseEntity`, `Category`, `Coffee`, `Ingredient`, `CoffeeIngredient`). Sin EF ni ASP.NET.
- `Starbucks.Persistence`: `StarbucksDbContext`, configuraciones Fluent API, seed, migraciones, `DependencyInjection`.
- `Starbucks.Application`: placeholder (`Class1.cs`), sin lógica todavía.
- `Starbucks.Api`: composición, Serilog, Scalar/OpenAPI, controladores.

## Completado

### EF Core y modelo

- Configuraciones `IEntityTypeConfiguration<T>` para `Category`, `Coffee`, `Ingredient`.
- `StarbucksDbContext.OnModelCreating` aplica configuraciones por ensamblado y expone `DbSet`s.
- Soft delete: `BaseEntity.IsActive`; `SaveChanges`/`SaveChangesAsync` convierten `Deleted` en `Modified` + `IsActive = false`.
- Filtro global `HasQueryFilter(x => x.IsActive)` en cada entidad.
- Many-to-many explícito `Coffee <-> Ingredient` vía `CoffeeIngredient` (`CoffeeId`, `IngredientId`), PK compuesta, sin `BaseEntity`.

### Filtro del join (fix warning 10622)

- `CoffeeIngredient` tiene filtro:
  `join.HasQueryFilter(link => link.Coffee.IsActive && link.Ingredient.IsActive);`
- El seeder consulta el join con `IgnoreQueryFilters()` para no reinsertar enlaces soft-deleted.
- No genera cambio de esquema; la migración vacía se generó y eliminó. Snapshot limpio.

### Seed

- `Seeding/SeedData/seed.json` embebido: 8 categorías, 38 ingredientes, 40 coffees, 117 enlaces.
- `SeedDataLoader` lee el recurso embebido una sola vez.
- `StarbucksSeeder` idempotente:
  - verifica existencia por `Id` con `IgnoreQueryFilters()`;
  - inserta solo lo faltante, por lotes (500) y dentro de transacción;
  - orden: categorías → ingredientes → coffees → `CoffeeIngredients`.
- `StarbucksSeedingExtensions` registra `UseSeeding`/`UseAsyncSeeding`.
- IDs fijos y determinísticos; no se compara por nombre.

### Base de datos

- Migración inicial: `20261211181413_InitialCreate`.
- SQLite en Development: `src/Starbucks.Api/appsettings.Development.json` → `Data Source=starbucks.db`.
- `appsettings.json` no define conexión (se provee por entorno en otros ambientes).
- `StarbucksDbContextFactory` (design-time) apunta a `src/Starbucks.Api/starbucks.db` si no hay `ConnectionStrings__DefaultConnection`, para alinear `dotnet ef` y `dotnet run`.

### Composición y DI

- `Starbucks.Persistence/DependencyInjection.cs`:
  - `AddPersistence(IConfiguration)`: lee `ConnectionStrings:DefaultConnection`, registra `StarbucksDbContext` con `UseSqlite` + `UseStarbucksSeeding`.
  - `InitializePersistenceAsync(IServiceProvider)`: `MigrateAsync` (aplica migraciones + seed).
- `Program.cs` quedó limpio: `builder.Services.AddPersistence(builder.Configuration)` y, solo en Development, `await app.Services.InitializePersistenceAsync()`.
- Producción/PostgreSQL: migraciones y seed se ejecutan en CI/CD, no al arrancar.

### Logging

- Serilog con `AnsiConsoleTheme.Code`, template `[HH:mm:ss NIVEL] Categoría  mensaje`.
- `UseSerilogRequestLogging()` → una línea por request.
- Niveles en `Serilog` de `appsettings.json`; por defecto `Microsoft.EntityFrameworkCore.Database.Command = Warning` (sin spam de SQL).
- Colores ANSI se desactivan automáticamente al redirigir a archivo.

### Documentación

- `README.md`: stack, estructura, configuración, ejecución, migraciones, seed, logging.
- `AGENTS.md`: reglas de arquitectura, EF Core, soft delete, many-to-many, seed, configuración, estilo.
- `docs/postgres-migration.md`: migración a PostgreSQL, migration bundles, locking, CI/CD y rollback.

## Archivos clave

| Archivo | Responsabilidad |
|---|---|
| `src/Starbucks.Persistence/DependencyInjection.cs` | Registro de EF + arranque (migraciones/seed) |
| `src/Starbucks.Persistence/StarbucksDbContext.cs` | DbSets, config por ensamblado, soft delete |
| `src/Starbucks.Persistence/StarbucksDbContextFactory.cs` | Creación del contexto en design-time (`dotnet ef`) |
| `src/Starbucks.Persistence/Configuration/*.cs` | Fluent API, filtros globales, relaciones |
| `src/Starbucks.Persistence/Seeding/*` | Carga y ejecución idempotente del seed |
| `src/Starbucks.Persistence/Migrations/*` | Migración inicial + snapshot |
| `src/Starbucks.Api/Program.cs` | Composición, Serilog, pipeline HTTP |
| `src/Starbucks.Api/appsettings*.json` | Connection string (Development) y config de Serilog |

## Validaciones ejecutadas

| Check | Resultado |
|---|---|
| `dotnet build Starbucks.slnx` | 0 warnings, 0 errors |
| `dotnet ef database update` | Aplica migración + seed |
| Segunda corrida | 0 migraciones, 0 inserts, conteos estables |
| `dotnet ef migrations has-pending-model-changes` | Sin cambios pendientes |
| Arranque API en Development | HTTP 200 en `/scalar/v1` |
| Warning EF `10622` | 0 apariciones |
| Filtro del join (soft delete de un coffee) | Enlaces ocultos en EF, filas crudas intactas |
| `dotnet list package --vulnerable` | Sin paquetes vulnerables |

Conteos del seed: `categories=8`, `ingredients=38`, `coffees=40`, `links=117`.

## Comandos útiles

```bash
dotnet build Starbucks.slnx
dotnet run --project src/Starbucks.Api
dotnet ef migrations add <Nombre> --project src/Starbucks.Persistence --output-dir Migrations
dotnet ef database update --project src/Starbucks.Persistence
dotnet ef migrations remove --project src/Starbucks.Persistence
dotnet ef dbcontext info --project src/Starbucks.Persistence
```

## Gotchas

- `CoffeeIngredient` no hereda de `BaseEntity`; su filtro depende de `Coffee`/`Ingredient`.
- El seeder **debe** mantener `IgnoreQueryFilters()` en el join; si no, conflictos de PK compuesta.
- `dotnet ef` usa el factory, no `AddPersistence`. Al pasar a PostgreSQL hay que actualizar el factory a `UseNpgsql`.
- `starbucks.db` se crea en `src/Starbucks.Api/` y no debe versionarse.
- EF Core 10 puede mostrar más parámetros que IDs (padding de `Contains` → `IN`); no son filas extra.
- No ejecutar `dotnet ef ... --no-build` después de agregar migraciones: usa el assembly anterior.

## Pendientes / próximos pasos

1. Implementar `Starbucks.Application` (servicios/DTOs) y endpoints reales en `Starbucks.Api` (hoy solo `AddControllers`).
2. Definir provider final y cadena Npgsql; actualizar `StarbucksDbContextFactory` en consecuencia.
3. Agregar project de tests (xUnit) y actualizar `AGENTS.md`/README con `dotnet test`.
4. Configurar pipeline CI/CD: `dotnet ef migrations bundle` + seed en despliegue.
5. Añadir `.gitignore` (incluir `*.db`, `bin/`, `obj/`) al inicializar el repositorio.
6. Opcional: `AddDbContextPool` en lugar de `AddDbContext` cuando haya carga real.

## Nota de persistencia

Engram no estaba disponible en la sesión (sin servidor MCP conectado), por eso el avance se guardó en este archivo.
