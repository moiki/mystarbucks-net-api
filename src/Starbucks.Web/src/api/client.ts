import type { components } from './schema'

export type CategoryDto = components['schemas']['CategoryDto']
export type CoffeeDto = components['schemas']['CoffeeDto']
export type IngredientDto = components['schemas']['IngredientDto']
export type ProblemDetails = components['schemas']['ProblemDetails']

export type ApiError = {
  status: number
  title: string
  detail?: string
  errors?: Record<string, string[]>
}

const API_URL = import.meta.env.VITE_API_URL

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function parseErrors(value: unknown): Record<string, string[]> | undefined {
  if (!isRecord(value)) return undefined
  const entries = Object.entries(value)
  if (entries.length === 0) return undefined
  const errors: Record<string, string[]> = {}
  for (const [key, v] of entries) {
    if (Array.isArray(v) && v.every((item) => typeof item === 'string')) {
      errors[key] = v
    }
  }
  return Object.keys(errors).length > 0 ? errors : undefined
}

async function parseProblemDetails(response: Response): Promise<ApiError> {
  const contentType = response.headers.get('content-type') ?? ''
  if (contentType.includes('application/json')) {
    const data: unknown = await response.json().catch(() => undefined)
    if (isRecord(data)) {
      const pd = data as ProblemDetails & { errors?: unknown }
      return {
        status: typeof pd.status === 'number' ? pd.status : response.status,
        title: typeof pd.title === 'string' && pd.title ? pd.title : 'Request error',
        detail: typeof pd.detail === 'string' ? pd.detail : undefined,
        errors: parseErrors(pd.errors),
      }
    }
  }
  return {
    status: response.status,
    title: response.status === 404 ? 'Not found' : 'Request error',
    detail: `The API responded with status ${response.status}.`,
  }
}

async function getJson<T>(path: string): Promise<T> {
  const response = await fetch(`${API_URL}${path}`, {
    headers: { Accept: 'application/json' },
  })
  if (!response.ok) {
    throw await parseProblemDetails(response)
  }
  return (await response.json()) as T
}

export function getCategories(): Promise<CategoryDto[]> {
  return getJson<CategoryDto[]>('/api/Category')
}

export function getCoffees(): Promise<CoffeeDto[]> {
  return getJson<CoffeeDto[]>('/api/Coffee')
}

export function getCoffeeIngredients(coffeeId: string): Promise<IngredientDto[]> {
  return getJson<IngredientDto[]>(`/api/Coffee/${encodeURIComponent(coffeeId)}/ingredients`)
}

export function formatPrice(price: number | string | null | undefined): string | null {
  if (price === null || price === undefined) return null
  const value = typeof price === 'number' ? price : Number(price)
  if (!Number.isFinite(value)) return null
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: 'USD',
    minimumFractionDigits: 2,
  }).format(value)
}

export function getErrorMessage(error: unknown): string {
  if (isRecord(error) && typeof error.title === 'string') {
    const apiError = error as ApiError
    const parts = [apiError.title]
    if (apiError.detail) parts.push(apiError.detail)
    if (apiError.errors) {
      const fieldMessages = Object.values(apiError.errors).flat()
      if (fieldMessages.length > 0) parts.push(fieldMessages.join(' '))
    }
    return parts.join('. ')
  }
  if (error instanceof Error) return error.message
  return 'Could not load the information.'
}
