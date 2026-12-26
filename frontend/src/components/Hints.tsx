import type { Hints, Item } from '../lib/types'
import { ItemContent } from './Item'

/** Hints one below the other, or side by side if they are pictures; hidden ones keep their place. */
export function HintsBoard({ hints, compact = false }: { hints: Hints; compact?: boolean }) {
  const slots = Array.from({ length: hints.total }, (_, i) => hints.items[i] as Item | undefined)

  if (hints.items.some((item) => item.images.length > 0))
    return (
      <ol className="grid gap-6" style={{ gridTemplateColumns: `repeat(${hints.total}, minmax(0, 1fr))` }}>
        {slots.map((item, i) => (
          <li key={i} className={`flex flex-col items-center justify-center gap-3 text-center ${compact ? '' : 'h-[55vh]'}`}>
            {item ? (
              <>
                {item.images.map((url) => (
                  <img key={url} src={url} alt="" className={`w-full object-contain ${compact ? 'h-[32vh]' : 'min-h-0 flex-1'}`} />
                ))}
                {item.text && <span className="text-3xl font-bold">{item.text}</span>}
                {item.name && <span className="text-brass text-2xl font-bold">{item.name}</span>}
              </>
            ) : (
              <span className="border-rail text-rail font-display grid h-full w-full place-content-center rounded-xl border-2 text-8xl">
                {i + 1}
              </span>
            )}
          </li>
        ))}
      </ol>
    )

  if (compact) return <p className="text-3xl">{hints.items.map((item) => item.text).join(' · ')}</p>
  return (
    <ol className="space-y-5 text-5xl font-bold">
      {slots.map((item, i) => (
        <li key={i} className="border-rail flex gap-6 rounded-xl border-2 px-6 py-4">
          <span className="text-brass">{i + 1}</span>
          {item?.text ?? <span className="text-rail">…</span>}
        </li>
      ))}
    </ol>
  )
}

/** The visible hints on the phone, side by side if they are pictures. */
export function HintList({ hints, imageClass, textClass }: { hints: Hints; imageClass: string; textClass: string }) {
  return (
    <ul className={hints.items.some((hint) => hint.images.length) ? 'flex flex-wrap gap-2' : textClass}>
      {hints.items.map((hint) => (
        <li key={hint.label}>
          <ItemContent item={hint} imageClass={imageClass} />
        </li>
      ))}
    </ul>
  )
}
