# Starbucks.Web

Frontend de lectura para la carta de Starbucks. Muestra categorías, bebidas e ingredientes reales desde la API.

## Requisitos

- Node.js + pnpm
- API corriendo en `http://localhost:5100` (ver `../..` / README raíz)

## Configuración

```bash
cp .env.example .env.development
# Ajusta VITE_API_URL si la API corre en otro puerto
```

Variable usada:

- `VITE_API_URL`: URL base de la API (ej. `http://localhost:5100`).

## Ejecutar

Desde `src/Starbucks.Web`:

```bash
pnpm install
pnpm dev
```

La app queda en `http://localhost:5173`.

## Tipos desde OpenAPI

Con la API en ejecución:

```bash
pnpm api:types
```

Genera `src/api/schema.d.ts` (no editar a mano).

## Calidad

```bash
pnpm lint
pnpm build
```

## Alcance

Solo lectura: categorías, cafés e ingredientes. No incluye login, carrito, pagos ni CRUD.
