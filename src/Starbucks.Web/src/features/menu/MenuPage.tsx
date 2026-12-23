import { useEffect, useMemo, useState } from 'react'
import {
  formatPrice,
  getCategories,
  getCoffeeIngredients,
  getCoffees,
  getErrorMessage,
  type CategoryDto,
  type CoffeeDto,
  type IngredientDto,
} from '../../api/client'
import { StatusMessage } from '../../components/StatusMessage'

type LoadState = 'loading' | 'ready' | 'error'

type CategoryGroup = {
  key: string
  name: string
  description?: string
  coffees: CoffeeDto[]
}

const ALL_CATEGORY = '__all__'
const UNCATEGORIZED = '__uncategorized__'

function categoryLabel(category: CategoryDto): string | null {
  const name = category.name?.trim()
  return name ? name : null
}

export function MenuPage() {
  const [categories, setCategories] = useState<CategoryDto[]>([])
  const [coffees, setCoffees] = useState<CoffeeDto[]>([])
  const [ingredientsByCoffee, setIngredientsByCoffee] = useState<Record<string, IngredientDto[]>>({})
  const [state, setState] = useState<LoadState>('loading')
  const [error, setError] = useState<string | null>(null)
  const [activeCategory, setActiveCategory] = useState<string>(ALL_CATEGORY)
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    let cancelled = false

    async function load() {
      setState('loading')
      setError(null)
      try {
        const [categoriesData, coffeesData] = await Promise.all([getCategories(), getCoffees()])
        if (cancelled) return

        const coffeeIds = coffeesData
          .map((coffee) => coffee.id)
          .filter((id): id is string => typeof id === 'string' && id.length > 0)

        const ingredientEntries = await Promise.all(
          coffeeIds.map(async (id) => {
            try {
              const ingredients = await getCoffeeIngredients(id)
              return [id, ingredients] as const
            } catch {
              // Ingredients are supplementary; a failure here should not hide the menu.
              return [id, [] as IngredientDto[]] as const
            }
          }),
        )

        if (cancelled) return

        setCategories(categoriesData)
        setCoffees(coffeesData)
        setIngredientsByCoffee(Object.fromEntries(ingredientEntries))
        setState('ready')
      } catch (err) {
        if (cancelled) return
        setError(getErrorMessage(err))
        setState('error')
      }
    }

    void load()
    return () => {
      cancelled = true
    }
  }, [reloadKey])

  const groups = useMemo<CategoryGroup[]>(() => {
    const knownIds = new Set(
      categories.map((c) => c.id).filter((id): id is string => typeof id === 'string' && id.length > 0),
    )

    const byCategory = new Map<string, CoffeeDto[]>()
    const uncategorized: CoffeeDto[] = []

    for (const coffee of coffees) {
      const categoryId = coffee.categoryId
      if (typeof categoryId === 'string' && knownIds.has(categoryId)) {
        const list = byCategory.get(categoryId) ?? []
        list.push(coffee)
        byCategory.set(categoryId, list)
      } else {
        uncategorized.push(coffee)
      }
    }

    const result: CategoryGroup[] = []
    for (const category of categories) {
      const id = category.id
      const name = categoryLabel(category)
      if (typeof id !== 'string' || !name) continue
      const items = byCategory.get(id) ?? []
      if (items.length === 0) continue
      result.push({
        key: id,
        name,
        description: category.description?.trim() || undefined,
        coffees: items,
      })
    }

    if (uncategorized.length > 0) {
      result.push({
        key: UNCATEGORIZED,
        name: 'Other drinks',
        coffees: uncategorized,
      })
    }

    // If categories endpoint was empty but coffees exist, show them as a single group.
    if (result.length === 0 && coffees.length > 0) {
      result.push({ key: UNCATEGORIZED, name: 'Drinks', coffees })
    }

    return result
  }, [categories, coffees])

  const visibleGroups = useMemo(() => {
    if (activeCategory === ALL_CATEGORY) return groups
    return groups.filter((group) => group.key === activeCategory)
  }, [groups, activeCategory])

  const navItems = useMemo(() => {
    const items = [{ key: ALL_CATEGORY, name: 'All' }]
    for (const group of groups) {
      items.push({ key: group.key, name: group.name })
    }
    return items
  }, [groups])

  return (
    <div className="min-h-screen bg-leche text-bosque">
      <a
        href="#content"
        className="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-50 focus:bg-menta focus:px-4 focus:py-2 focus:text-bosque focus:outline focus:outline-2 focus:outline-verde"
      >
        Skip to content
      </a>

      <header className="bg-bosque text-leche">
        <div className="mx-auto max-w-6xl px-6 py-10 sm:px-8 sm:py-14">
          <p className="text-sm font-medium tracking-[0.28em] text-menta uppercase">The bar</p>
          <h1 className="mt-4 max-w-3xl font-display text-5xl leading-none font-bold uppercase tracking-tight sm:text-7xl">
            Coffee menu
          </h1>
          <p className="mt-5 max-w-2xl text-base leading-7 text-menta/90 sm:text-lg">
            Drinks made to order. Choose a category and discover what's on the bar.
          </p>
        </div>
        <div className="h-1 bg-dorado" aria-hidden="true" />
      </header>

      <nav
        aria-label="Categories"
        className="sticky top-0 z-20 border-b border-bosque/15 bg-leche/95 backdrop-blur"
      >
        <div className="mx-auto flex max-w-6xl gap-2 overflow-x-auto px-6 py-3 sm:px-8">
          {navItems.map((item) => {
            const active = activeCategory === item.key
            return (
              <button
                key={item.key}
                type="button"
                onClick={() => setActiveCategory(item.key)}
                aria-pressed={active}
                aria-current={active ? 'true' : undefined}
                className={[
                  'shrink-0 border-b-2 px-3 py-2 text-sm font-semibold tracking-wide transition-colors',
                  'focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-verde',
                  active
                    ? 'border-verde bg-menta text-bosque'
                    : 'border-transparent text-bosque/75 hover:border-bosque/30 hover:text-bosque',
                ].join(' ')}
              >
                {item.name}
              </button>
            )
          })}
        </div>
      </nav>

      <main id="content" className="mx-auto max-w-6xl px-6 py-10 sm:px-8 sm:py-14">
        {state === 'loading' ? (
          <StatusMessage title="Preparing the menu" detail="Loading categories and drinks…" />
        ) : null}

        {state === 'error' ? (
          <StatusMessage
            tone="error"
            title="We couldn't load the menu"
            detail={error ?? 'Something went wrong while contacting the API.'}
            actionLabel="Try again"
            onAction={() => setReloadKey((k) => k + 1)}
          />
        ) : null}

        {state === 'ready' && visibleGroups.length === 0 ? (
          <StatusMessage
            title="No drinks to show"
            detail="The menu is empty for now."
          />
        ) : null}

        {state === 'ready' ? (
          <div className="space-y-14">
            {visibleGroups.map((group) => (
              <section key={group.key} aria-labelledby={`cat-${group.key}`}>
                <div className="border-b border-bosque/20 pb-4">
                  <h2
                    id={`cat-${group.key}`}
                    className="font-display text-3xl font-bold uppercase tracking-wide text-bosque sm:text-4xl"
                  >
                    {group.name}
                  </h2>
                  {group.description ? (
                    <p className="mt-2 max-w-3xl text-base leading-7 text-bosque/75">
                      {group.description}
                    </p>
                  ) : null}
                </div>

                <ul className="mt-2 grid grid-cols-1 gap-x-10 md:grid-cols-2">
                  {group.coffees.map((coffee, index) => (
                    <MenuItem
                      key={coffee.id ?? `${group.key}-${index}`}
                      coffee={coffee}
                      ingredients={coffee.id ? ingredientsByCoffee[coffee.id] ?? [] : []}
                    />
                  ))}
                </ul>
              </section>
            ))}
          </div>
        ) : null}
      </main>

      <footer className="border-t border-bosque/15">
        <div className="mx-auto flex max-w-6xl flex-col gap-2 px-6 py-8 text-sm text-bosque/70 sm:flex-row sm:items-end sm:justify-between sm:px-8">
          <p className="font-display text-lg uppercase tracking-wide text-bosque">Menu</p>
          <p>Prices and ingredients based on availability at the bar.</p>
        </div>
      </footer>
    </div>
  )
}

type MenuItemProps = {
  coffee: CoffeeDto
  ingredients: IngredientDto[]
}

function MenuItem({ coffee, ingredients }: MenuItemProps) {
  const name = coffee.name?.trim()
  const description = coffee.description?.trim()
  const price = formatPrice(coffee.price)
  const ingredientNames = ingredients
    .map((item) => item.name?.trim())
    .filter((value): value is string => Boolean(value))

  return (
    <li className="border-b border-bosque/15 py-5">
      <div className="flex items-baseline justify-between gap-4">
        <h3 className="text-lg font-semibold leading-7 text-bosque">
          {name || 'Unnamed drink'}
        </h3>
        {price ? <p className="shrink-0 text-base font-medium text-bosque">{price}</p> : null}
      </div>

      {description ? <p className="mt-2 text-sm leading-6 text-bosque/75">{description}</p> : null}

      {ingredientNames.length > 0 ? (
        <p className="mt-2 text-sm leading-6 text-verde">
          <span className="font-medium text-bosque/70">Ingredients: </span>
          {ingredientNames.join(' · ')}
        </p>
      ) : null}
    </li>
  )
}
