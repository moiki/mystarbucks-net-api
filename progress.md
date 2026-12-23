# Progress — Starbucks API

> Última actualización: 2026-12-22
> Estado: API CRUD completa para Category, Coffee e Ingredient (incluye relación Coffee ↔ Ingredient), con contratos DTO-only en Application y Api sin referencias a Domain. Pipeline de MediatR con logging + validación (FluentValidation) activo; manejo global de excepciones y Result pattern base implementados. CORS configurado con Options Pattern (`CorsOptions`) y orígenes explícitos por entorno. Sin tests automatizados todavía. Migración a PostgreSQL/Azure pendiente.

## Objetivo

API de catálogo Starbucks con .NET 10 + ASP.NET Core + EF Core 10, por capas.
Persistencia sobre SQLite en desarrollo, preparada para PostgreSQL/Azure con
migraciones y seed ejecutados desde CI/CD.

## Stack y versiones

- `global.json`: SDK 10.0.400 (`rollForward: latestFeature`; en esta máquina se usa 10.0.405), target `net10.0`.
- EF Core 10.0.15 · EF Core Sqlite 10.0.10 · Npgsql.EFCore.PostgreSQL 10.0.4 (referenciado, aún no activado).
- Serilog.AspNetCore 10.0.0.
- Scalar.AspNetCore 3.4.4 + Microsoft.AspNetCore.OpenApi 10.0.16.
- FluentValidation.DependencyInjectionExtensions 11.12.0 (usado para validators + pipeline).
- Librerías propias: `core/Core.Mappy` (mapper por reflexión) y `core/Core.MediatOR` (mediador + Scrutor + pipeline behaviors).

## Arquitectura

```
Api -> Application -> Persistence -> Domain
Application -> Core.Mappy, Core.MediatOR, FluentValidation
```

- `Starbucks.Domain`: entidades (`BaseEntity`, `Category`, `Coffee`, `Ingredient`, `CoffeeIngredient`). Sin EF ni ASP.NET.
- `Starbucks.Persistence`: `StarbucksDbContext`, configuraciones Fluent API, seed, migraciones, `DependencyInjection`.
- `Starbucks.Application`: DTOs, `MappingProfile`, Commands/Queries (handlers), validators FluentValidation, behaviors de pipeline, `Common/Results` (Result pattern) y `Common/ValidationException` (contrato de validación propio), `DependencyInjection`.
- `Starbucks.Api`: composición (`Program.cs`), Serilog, Scalar/OpenAPI, controladores, `Infrastructure` (exception handlers + mapeo de `Result/Error` a HTTP). **No referencia `Starbucks.Domain` ni `Core.Mappy` ni `FluentValidation`** en su código fuente.

### Regla de capas aplicada (2026-12-22)

- El mapeo `Domain -> DTO` vive **dentro de los handlers de Application**, que inyectan `IMapper` y devuelven DTOs o `Result` con DTOs. Los controllers solo traducen resultados HTTP.
- Los fallos esperados de negocio deben fluir como `Result/Error` (Application) y traducirse a HTTP en Api (`ResultExtensions`). Las excepciones quedan para casos inesperados.
- `FluentValidation` se encapsula en Application: `ValidationBehavior` lanza `Starbucks.Application.Common.ValidationException` (contrato propio) y la Api la maneja sin depender del paquete FluentValidation.

## Completado

### EF Core y modelo

- Configuraciones `IEntityTypeConfiguration<T>` para `Category`, `Coffee`, `Ingredient`.
- `StarbucksDbContext.OnModelCreating` aplica configuraciones por ensamblado y expone `DbSet`s.
- Soft delete: `BaseEntity.IsActive`; `SaveChanges`/`SaveChangesAsync` convierten `Deleted` en `Modified` + `IsActive = false`.
- Filtro global `HasQueryFilter(x => x.IsActive)` en cada entidad.
- Many-to-many explícito `Coffee <-> Ingredient` vía `CoffeeIngredient` (`CoffeeId`, `IngredientId`), PK compuesta, sin `BaseEntity`.
- Filtro del join (fix warning 10622):
  `join.HasQueryFilter(link => link.Coffee.IsActive && link.Ingredient.IsActive);`

### Seed

- `Seeding/SeedData/seed.json` embebido: 8 categorías, 38 ingredientes, 40 coffees, 117 enlaces.
- `SeedDataLoader` lee el recurso embebido una sola vez.
- `StarbucksSeeder` idempotente: verifica existencia por `Id` con `IgnoreQueryFilters()`, inserta solo lo faltante por lotes (500) en transacción, en orden categorías → ingredientes → coffees → `CoffeeIngredients`.
- IDs fijos y determinísticos; no se compara por nombre.

### Base de datos y composición

- Migración inicial: `20261211181413_InitialCreate` (SQLite). No hay migración de PostgreSQL.
- SQLite en Development: `src/Starbucks.Api/appsettings.Development.json` → `Data Source=starbucks.db`.
- `Starbucks.Persistence/DependencyInjection.cs`: `AddPersistence(IConfiguration)` registra `StarbucksDbContext` con `UseSqlite` + `UseStarbucksSeeding`; `InitializePersistenceAsync(IServiceProvider)` ejecuta `MigrateAsync` (y dispara el seed).
- `Program.cs`: `AddPersistence`, `AddApplication`, `AddProblemDetails`, exception handlers (`ValidationExceptionHandler`, `GlobalExceptionHandler`), controllers, OpenAPI, Serilog/`UseSerilogRequestLogging`, `UseExceptionHandler`. Solo en Development invoca `InitializePersistenceAsync()`, `MapOpenApi()` y `MapScalarApiReference()`.
- Producción/PostgreSQL: migraciones y seed se ejecutan en CI/CD, no al arrancar.

### MediatR pipeline, validación y manejo de errores

- `Core.MediatOR` soporta pipeline behaviors (`IPipelineBehavior<TRequest,TResponse>`, `RequestHandlerDelegate<T>`); `RequestHandlerWrapper` resuelve behaviors y encadena la ejecución alrededor del handler.
- Registro de behaviors **explícito** en `Starbucks.Application/DependencyInjection.cs` (el scan de behaviors en Core.MediatOR está comentado): `LoggingBehavior<,>` y `ValidationBehavior<,>`, ambos `Transient`.
- `LoggingBehavior`: loguea inicio/fin del manejo de cada request.
- `ValidationBehavior`: ejecuta validators FluentValidation registrados para el request; si hay fallos, lanza `Starbucks.Application.Common.ValidationException` con errores agrupados por propiedad.
- Validators FluentValidation en `src/Starbucks.Application/Validators/` para commands/queries de Category, Ingredient y Coffee (incluye relaciones coffee-ingredient). Reglas alineadas a Fluent API: `Name` NotEmpty+MaxLength(100), `Description/Image` MaxLength(500), `Price > 0` y precisión/escala `(10,2)`, IDs NotEmpty (bloquea `Guid.Empty`).
- `ValidationExceptionHandler` (Api/Infrastructure): captura `Starbucks.Application.Common.ValidationException` y responde `400 ProblemDetails` con `errors` por campo. En Development explicita el ambiente (`[Development]` + `extensions.environment`); en producción omite esos detalles.
- `GlobalExceptionHandler` (Api/Infrastructure): última línea de defensa para excepciones inesperadas; responde `500 ProblemDetails`. En Development expone `[{EnvironmentName}] {exception.Message}` + `extensions.environment`; en producción mensaje genérico sin detalles internos.
- `ResultExtensions` (Api/Infrastructure): mapea `Error/Result` de Application a respuestas HTTP (`ToActionResult`/`ToHttpResult`/`ToProblem`), listo para adoptar en controllers/handlers.

### Result pattern base (Application)

- `src/Starbucks.Application/Common/Results/Error.cs`: `ErrorType` + `Error` record con factories (`Validation/Unauthorized/Forbidden/NotFound/Conflict/TooManyRequests/Failure`).
- `src/Starbucks.Application/Common/Results/Result.cs`: `Result` / `Result<T>` con invariantes, conversiones implícitas y `Match`.
- `src/Starbucks.Application/Common/ValidationException.cs`: excepción propia de validación (contrato Application → Api) para no exponer FluentValidation fuera de Application.

### Endpoints implementados

Todos usan `IMediator`, `CancellationToken`, DTOs y `Core.Mappy` en Application. Base: `http://localhost:5100` (perfil `http`, abre Scalar en `/scalar/v1`).

| Recurso | Endpoints | Notas |
|---|---|---|
| `Category` | `GET /api/Category`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` | DELETE soft-delete; POST `201` con `Location` |
| `Ingredient` | `GET /api/Ingredient`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` | igual patrón que Category |
| `Coffee` | `GET /api/Coffee`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` | POST/PUT validan que `CategoryId` exista (`404` si no) |
| Relación | `GET /api/Coffee/{id}/ingredients`, `POST /api/Coffee/{id}/ingredients`, `DELETE /api/Coffee/{id}/ingredients/{ingredientId}` | `POST` body `{ "ingredientId": "<guid>" }`; `404` si coffee/ingredient no existe, `409` si ya existe la relación; `DELETE` elimina la fila de unión (`CoffeeIngredient` no es soft-delete) |

Códigos: `200` GET/PUT, `201` POST (`CreatedAtAction`), `204` DELETE, `400` validación (DataAnnotations + FluentValidation vía pipeline), `404` no encontrado / referencia inválida, `409` relación duplicada. Errores con `ProblemDetails` (`UseExceptionHandler()` + handlers).

DTOs en `src/Starbucks.Application/Dtos/`: `CategoryDto`, `IngredientDto`, `CoffeeDto`, `CoffeeIngredientDto` (`sealed record` con `init`) + requests `Create*Request`, `Update*Request`, `AddCoffeeIngredientRequest` con DataAnnotations (`Name` required/max 100, `Description`/`Image` max 500, `Price` range).

### Herramientas de desarrollo

- `dev.sh` en la raíz: limpia puerto 5100 y watchers, `dotnet restore Starbucks.slnx`, avisa si hay cambios de modelo sin migrar y arranca `dotnet watch run --project src/Starbucks.Api --launch-profile http` (abre Scalar).
- `Directory.Build.targets` en la raíz: workaround temporal para https://github.com/dotnet/sdk/issues/54309 en macOS, normaliza `IntermediateOutputPath` (`\` → `/`) para evitar `Failed to read '.../obj\Debug/net10.0/staticwebassets.development.json'`. **Quitar cuando el SDK lo corrija.**
- `src/Starbucks.Api/Starbucks.Api.http`: ejemplos de todos los endpoints (incluye casos 404 y 409).

### Documentación

- `README.md`: stack, estructura, configuración, ejecución, migraciones, seed, logging, validación y manejo de errores.
- `AGENTS.md`: reglas de arquitectura, EF Core, soft delete, many-to-many, seed, configuración, estilo.
- `docs/postgres-migration.md`: plan de migración a PostgreSQL; checklist final aún desmarcada.

## Historial de commits reciente

```
ded0c3f Add coffee and ingredient endpoints with DTO-based contracts
e54b7a4 Add category CRUD endpoints and dev tooling
afe86c4 Implementing my Mapper
f5999ee first commit
```

## Archivos clave

| Archivo | Responsabilidad |
|---|---|
| `dev.sh`, `Directory.Build.targets` | Arranque con watch en macOS y workaround de separadores |
| `src/Starbucks.Persistence/DependencyInjection.cs` | Registro de EF + arranque (migraciones/seed) |
| `src/Starbucks.Persistence/StarbucksDbContext.cs` | DbSets, config por ensamblado, soft delete |
| `src/Starbucks.Persistence/StarbucksDbContextFactory.cs` | Creación del contexto en design-time (`dotnet ef`) |
| `src/Starbucks.Persistence/Configuration/*.cs` | Fluent API, filtros globales, relaciones |
| `src/Starbucks.Persistence/Seeding/*` | Carga y ejecución idempotente del seed |
| `src/Starbucks.Application/DependencyInjection.cs` | `AddApplication`: Mappy + MediatOR + validators + behaviors explícitos |
| `src/Starbucks.Application/Abstractions/*Behavior.cs` | Logging/Validation pipeline behaviors |
| `src/Starbucks.Application/Validators/*.cs` | Validators FluentValidation por command/query |
| `src/Starbucks.Application/Common/Results/*` | Result pattern (`Error`, `Result`, `Result<T>`) |
| `src/Starbucks.Application/Common/ValidationException.cs` | Contrato de validación propio (sin exponer FluentValidation a Api) |
| `src/Starbucks.Application/Mapping/MappingProfile.cs` | Maps Domain → DTO (Category, Coffee, Ingredient, CoffeeIngredient) |
| `src/Starbucks.Application/{Categories,Coffees,Ingredients}/` | Queries/Commands con handlers que devuelven DTOs |
| `src/Starbucks.Api/Infrastructure/*ExceptionHandler.cs` | Manejo de excepciones de validación e inesperadas (ProblemDetails) |
| `src/Starbucks.Api/Infrastructure/ResultExtensions.cs` | Mapeo `Error/Result` → HTTP (ProblemDetails/ActionResult) |
| `src/Starbucks.Api/Controllers/*Controller.cs` | Adaptadores HTTP (`IMediator` únicamente) |
| `src/Starbucks.Api/Program.cs` | Composición, Serilog, ProblemDetails, exception handlers, pipeline HTTP |
| `src/Starbucks.Api/Starbucks.Api.http` | Requests manuales de todos los endpoints |

## Validaciones ejecutadas

| Check | Resultado |
|---|---|
| `dotnet build Starbucks.slnx` | 0 warnings, 0 errors (tras cada entrega) |
| `grep -R "Starbucks.Domain" src/Starbucks.Api --include=*.cs` | Sin coincidencias |
| `dotnet ef database update` | Aplica migración + seed |
| Segunda corrida | 0 migraciones, 0 inserts, conteos estables |
| Warning EF `10622` | 0 apariciones |
| `dotnet list package --vulnerable` | Sin paquetes vulnerables (validación previa) |

Conteos del seed: `categories=8`, `ingredients=38`, `coffees=40`, `links=117`.

## Comandos útiles

```bash
./dev.sh
dotnet build Starbucks.slnx
dotnet run --project src/Starbucks.Api
dotnet ef migrations add <Nombre> --project src/Starbucks.Persistence --output-dir Migrations
dotnet ef database update --project src/Starbucks.Persistence
dotnet ef migrations remove --project src/Starbucks.Persistence
dotnet ef dbcontext info --project src/Starbucks.Persistence
```

## Gotchas

- `CoffeeIngredient` no hereda de `BaseEntity`; su filtro depende de `Coffee`/`Ingredient`. Al quitar una relación se usa `Remove` sobre la fila de unión (físico, correcto); al borrar Coffee/Ingredient se usa `MarkAsDeleted()`.
- El seeder **debe** mantener `IgnoreQueryFilters()` en el join; si no, conflictos de PK compuesta.
- `dotnet ef` usa el factory, no `AddPersistence`. Al pasar a PostgreSQL hay que actualizar el factory a `UseNpgsql`.
- `starbucks.db` se crea en `src/Starbucks.Api/` y no debe versionarse.
- EF Core 10 puede mostrar más parámetros que IDs (padding de `Contains` → `IN`); no son filas extra.
- No ejecutar `dotnet ef ... --no-build` después de agregar migraciones: usa el assembly anterior.
- `Core.Mappy` requiere que el DTO destino tenga constructor sin parámetros y propiedades escribibles (`init` sirve); por eso los DTOs de respuesta no son `record` posicionales.
- `Core.MediatOR` cachea wrappers por **tipo de request**, no por response: cada request debe tener un único `TResponse`.
- `dev.sh` muestra un aviso de `dotnet ef migrations has-pending-model-changes` porque `Starbucks.Api` no referencia `Microsoft.EntityFrameworkCore.Design` (el startup project usado por EF tools); no bloquea el arranque.
- Los behaviors de Core.MediatOR se registran de forma **explícita** en `AddApplication` (el scan por Scrutor en `Core.MediatOR/ServiceCollectionExtention.cs` está comentado). Si se agregan nuevos behaviors, registrarlos ahí.
- La validación de negocio/entrada usa FluentValidation en Application pero la excepción que cruza a Api es `Starbucks.Application.Common.ValidationException` (no `FluentValidation.ValidationException`) para no acoplar Api al paquete FluentValidation.
- `ResultExtensions` está lista para adoptar; los handlers/controllers existentes aún usan sus `Result`/status específicos por comando (migración gradual pendiente).

## Pendientes / próximos pasos

1. Adoptar gradualmente `Result/Error` en handlers/controllers existentes (reemplazar `Result` por comando + mapeo manual por status donde aplique) usando `ResultExtensions`.
2. Agregar proyecto de tests (xUnit) cubriendo handlers, validators, behaviors y endpoints; actualizar `AGENTS.md`/README con `dotnet test`.
3. Definir provider final y cadena Npgsql; actualizar `StarbucksDbContextFactory` y regenerar migraciones para PostgreSQL; marcar checklist de `docs/postgres-migration.md`.
4. Configurar pipeline CI/CD: `dotnet ef migrations bundle` + seed en despliegue.
5. Limpiar dependencias sin uso (`Newtonsoft.Json`, Npgsql mientras no se active, paquete prerelease `SQLitePCLRaw.lib.e_sqlite3`) y quitar `using Microsoft.VisualBasic.FileIO;` de `Coffee.cs`.
6. Opcional: resolver el aviso de `dotnet-ef` en `dev.sh` (referenciar `Microsoft.EntityFrameworkCore.Design` desde `Starbucks.Api` o cambiar el startup project de la comprobación).
7. Opcional: `AddDbContextPool` en lugar de `AddDbContext` cuando haya carga real.

## Nota de persistencia

Engram no estaba disponible en la sesión (sin servidor MCP conectado), por eso el avance se guarda en este archivo.

## Frontend (Starbucks.Web) — 2026-12-22

- Creado `src/Starbucks.Web` con Vite (`react-ts`) + pnpm.
- Stack real: React 19, TypeScript `~5.9.3` (strict en `tsconfig.app.json`), Vite 8, Tailwind CSS v4 vía `@tailwindcss/vite`, `openapi-typescript` (dev) para generar tipos.
- Nota: el scaffold traía TS 7.x; se ajustó a TS 5.9.x porque `openapi-typescript@7.13.0` falló en runtime con TS 7 (`createKeywordTypeNode` undefined). Sin otras dependencias agregadas.
- Contrato: tipos generados desde `http://localhost:5100/openapi/v1.json` en `src/api/schema.d.ts` (script `pnpm api:types`). No editado a mano.
- Conexión: `.env.development` / `.env.example` con `VITE_API_URL=http://localhost:5100`. Cliente `fetch` nativo en `src/api/client.ts` (chequea `response.ok`, maneja `ProblemDetails` + `errors`). Componentes no llaman a `fetch`.
- UI: carta de lectura (categorías, cafés e ingredientes) agrupada por categoría, nav sticky, estados carga/error(reintentar)/vacío. Datos reales de la API; sin mock/hardcode de catálogo. Precio se muestra solo si la API lo entrega.
- UI en inglés (textos de interfaz); los datos de catálogo se muestran tal como llegan de la API.
- Script `runapp.sh` en raíz: levanta API en Development y luego frontend, abre el navegador en `http://localhost:5173` (no en Scalar).
- Validaciones ejecutadas: `pnpm lint` OK; `pnpm build` OK (tsc + vite). `curl` a API confirmó 200 en `/api/Category` y `/api/Coffee`; dev server respondió HTTP 200 en `http://localhost:5173`.
- No verificado visualmente en navegador (375px/1280px) por limitación del entorno; se usó layout responsive (1 col móvil / 2 cols `md`). CORS no mostró error en la prueba real contra API local.
