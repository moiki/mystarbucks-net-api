type StatusMessageProps = {
  tone?: 'neutral' | 'error'
  title: string
  detail?: string
  actionLabel?: string
  onAction?: () => void
}

export function StatusMessage({
  tone = 'neutral',
  title,
  detail,
  actionLabel,
  onAction,
}: StatusMessageProps) {
  return (
    <div
      className={`border-t border-bosque/15 py-10 ${tone === 'error' ? 'text-bosque' : 'text-bosque/80'}`}
      role={tone === 'error' ? 'alert' : 'status'}
      aria-live={tone === 'error' ? 'assertive' : 'polite'}
    >
      <p className="font-display text-2xl uppercase tracking-wide text-bosque">{title}</p>
      {detail ? <p className="mt-3 max-w-2xl text-base leading-7">{detail}</p> : null}
      {actionLabel && onAction ? (
        <button
          type="button"
          onClick={onAction}
          className="mt-6 inline-flex items-center border border-bosque px-4 py-2 text-sm font-semibold tracking-wide text-bosque transition-colors hover:bg-menta focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-verde"
        >
          {actionLabel}
        </button>
      ) : null}
    </div>
  )
}
