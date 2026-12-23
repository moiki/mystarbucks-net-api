# Migración a PostgreSQL: seed en CI/CD

## Contexto

Hoy el proyecto usa **SQLite en desarrollo** y, al arrancar en `Development`, `Program.cs` ejecuta `MigrateAsync()`, lo que a su vez dispara el seed mediante `UseSeeding` / `UseAsyncSeeding`.

Cuando migremos a **PostgreSQL (Azure Database for PostgreSQL / Npgsql)**, la decisión es:

> **El seed debe formar parte del proceso de CI/CD y NO del arranque de la aplicación.**

Motivos:

- Varias instancias de la app pueden arrancar en paralelo. Aunque EF protege el seed con el lock de migraciones, no queremos que la app haga DDL ni escrituras de inicialización en producción.
- La app no debería tener permisos para modificar el esquema.
- El pipeline deja trazabilidad de qué migración y qué seed se aplicaron.
- El arranque de la app debe ser rápido y determinista.

## Estado actual

- Provider: SQLite (`UseSqlite`).
- Migraciones: `src/Starbucks.Persistence/Migrations` (generadas para SQLite).
- Seed: `UseSeeding` / `UseAsyncSeeding` registrados en las opciones del `DbContext`.
- Arranque: `MigrateAsync()` solo en `Development`.
- Diseño: `StarbucksDbContextFactory` resuelve conexión por env vars (`ConnectionStrings__PostgresDb` > `ConnectionStrings__DefaultConnection`) o fallback a `Data Source=starbucks.db`.

## Pasos para migrar a PostgreSQL

### 1. Configurar la conexión

La conexión se resuelve mediante Options Pattern (`ConnectionStringsOptions`, sección `ConnectionStrings`) en `Starbucks.Persistence`.
Precedencia: `ConnectionStrings:PostgresDb` (PostgreSQL, recomendado) > `ConnectionStrings:DefaultConnection` (fallback, p. ej. SQLite local).

Configurar la connection string de PostgreSQL como user secret local, variable de entorno o secreto del pipeline:

```bash
# User secrets (local)
dotnet user-secrets set "ConnectionStrings:PostgresDb" "Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require" --project src/Starbucks.Api

# Variable de entorno / pipeline
ConnectionStrings__PostgresDb="Host=...;Port=5432;Database=starbucks;Username=...;Password=...;SSL Mode=Require"
```

No versionar credenciales. Usar Azure Key Vault, GitHub Secrets, Azure DevOps variable groups o Managed Identity según el entorno.

### 2. Cambiar/seleccionar el provider

`AddPersistence` ya selecciona el provider por Options Pattern según la connection string configurada:
- Si existe `ConnectionStrings:PostgresDb` (user secret / env), usa `UseNpgsql(...)`.
- Si no, usa `ConnectionStrings:DefaultConnection` con `UseSqlite(...)`.

`StarbucksDbContextFactory` aplica la misma regla para `dotnet ef` (lee `ConnectionStrings__PostgresDb` y `ConnectionStrings__DefaultConnection`).

Para activar PostgreSQL no se requiere cambiar código: basta con configurar `ConnectionStrings:PostgresDb`. El paquete `Npgsql.EntityFrameworkCore.PostgreSQL` ya está referenciado en `Starbucks.Persistence`.

### 3. Regenerar las migraciones para PostgreSQL

**Las migraciones de EF Core son específicas del provider.** No reutilizar las migraciones de SQLite.

Antes del primer despliegue a PostgreSQL:

1. Eliminar la carpeta `src/Starbucks.Persistence/Migrations` de SQLite (o moverla a una rama de respaldo).
2. Generar una migración inicial nueva con el provider PostgreSQL:

```bash
dotnet ef migrations add InitialPostgres \
  --project src/Starbucks.Persistence \
  --output-dir Migrations
```

3. Revisar el SQL generado:

```bash
dotnet ef migrations script \
  --project src/Starbucks.Persistence \
  --output migrations.sql
```

Si la base ya tiene datos en producción, no generar un `InitialPostgres` que intente recrear tablas: crear una migración de baseline y documentar el procedimiento con el equipo.

### 4. Quitar la migración/seed del arranque de la app

En `Program.cs`, eliminar el bloque de `MigrateAsync` de producción. Puede quedar solo para `Development` si se desea comodidad local:

```csharp
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<StarbucksDbContext>();
    await db.Database.MigrateAsync();
}
```

En `Production` la app **no** debe llamar `MigrateAsync` ni `EnsureCreatedAsync`. Solo debe conectarse y servir tráfico cuando la base ya esté lista.

El registro `options.UseStarbucksSeeding()` puede permanecer: solo se ejecuta cuando EF realiza una migración o creación de base de datos. Si la app no llama `Migrate`/`EnsureCreated`, el seed no corre desde la app.

### 5. Ejecutar migraciones + seed en CI/CD

`UseSeeding` / `UseAsyncSeeding` se ejecutan como parte de:

- `dotnet ef database update`
- `Migrate` / `MigrateAsync`
- `EnsureCreated` / `EnsureCreatedAsync`
- Un migration bundle

Por lo tanto, el pipeline puede ejecutar:

```bash
dotnet ef database update \
  --project src/Starbucks.Persistence \
  --configuration Release
```

Eso aplica migraciones pendientes y luego ejecuta el seed idempotente (solo inserta lo que falta).

> El `StarbucksDbContextFactory` debe conservar `UseStarbucksSeeding()`. Es lo que garantiza que `dotnet ef database update` y el migration bundle ejecuten el seed.

Alternativa recomendada para producción: **migration bundle**.

```bash
dotnet ef migrations bundle \
  --project src/Starbucks.Persistence \
  --output ./artifacts/efbundle \
  --self-contained

./artifacts/efbundle --connection "$ConnectionStrings__DefaultConnection"
```

El bundle también invoca `UseSeeding`. Programar el bundle como un **job único** antes del despliegue de la app.

> Importante: si el pipeline aplica migraciones con un **script SQL** ejecutado por una herramienta externa, `UseSeeding` **no** se ejecuta. En ese caso se necesita un paso adicional (un CLI o job que invoque el seeder) o cambiar a `dotnet ef database update` / bundle.

### 6. Evitar ejecuciones concurrentes

- Ejecutar migraciones/seed en **un solo job** del pipeline, nunca en cada réplica de la app.
- Usar el migration lock de EF (Npgsql lo implementa con advisory locks).
- Si se usa un script externo, adquirir un advisory lock explícito o coordinar con el equipo de base de datos.
- No ejecutar `dotnet ef database update` en paralelo con el despliegue de la app.

### 7. Secuencia de despliegue recomendada

1. Build + tests.
2. Publicar la app y el migration bundle como artefactos.
3. Ejecutar el migration bundle contra PostgreSQL (aplica migraciones + seed).
4. Verificar que el seed terminó correctamente.
5. Desplegar/actualizar la app.
6. Smoke test contra la API.

### 8. Verificación

Después del pipeline, validar:

```sql
SELECT COUNT(*) FROM "Categories";
SELECT COUNT(*) FROM "Ingredients";
SELECT COUNT(*) FROM "Coffees";
SELECT COUNT(*) FROM "CoffeeIngredients";
```

Y confirmar que una segunda ejecución del paso de migración no duplica datos (idempotencia).

### 9. Rollback

- Las migraciones de EF no siempre son reversibles de forma automática. Definir el procedimiento con el equipo antes de producción.
- Tener un backup de PostgreSQL antes de aplicar cambios de esquema.
- Si el seed inserta datos nuevos, documentar cómo revertirlos (por IDs fijos del seed) antes de ejecutar.

## Checklist final

- [ ] Provider cambiado a `UseNpgsql` en `Program.cs` y en `StarbucksDbContextFactory`.
- [ ] Migraciones regeneradas para PostgreSQL.
- [ ] `MigrateAsync` eliminado del arranque en `Production`.
- [ ] El pipeline ejecuta migraciones + seed en un job único.
- [ ] El pipeline usa migration bundle o `dotnet ef database update`.
- [ ] La app no tiene permisos de DDL en producción.
- [ ] Backup y plan de rollback definidos.
- [ ] Segunda ejecución del pipeline verificada como idempotente.
