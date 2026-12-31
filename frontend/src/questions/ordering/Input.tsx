import { ItemContent, Label, itemName } from '../../components/Item'
import { parseIndexes } from '../../lib/answers'
import type { InputProps, QuestionWith } from '../types'
import { position, useDragSort } from './useDragSort'

/** Tap the items one after the other; those already in line can still be moved. The first slot lists them in order. */
export function Input({ question, values, disabled, onChange }: InputProps<QuestionWith<'ordering'>>) {
  const { items, nameItems } = question.ordering
  const chosen = parseIndexes(values[0])
  const open = items.map((_, i) => i).filter((i) => !chosen.includes(i))
  const set = (next: number[]) => onChange(values.with(0, next.join(',')))
  const move = (from: number, to: number) => {
    // The time may have run out while dragging.
    if (!disabled) set(chosen.toSpliced(from, 1).toSpliced(to, 0, chosen[from]))
  }
  const { list, drag, handle, shift } = useDragSort(disabled, move)

  // Fingers drag instead, and names need the room.
  const arrow = `btn size-11 shrink-0 p-0 ${nameItems ? 'sr-only' : 'pointer-coarse:sr-only'}`
  const nameField = (item: number) => (
    <input
      className="field min-w-0 flex-1"
      placeholder="Name"
      aria-label={`Name von ${itemName(items[item])}`}
      value={values[item + 1]}
      maxLength={300}
      disabled={disabled}
      autoComplete="off"
      autoCorrect="off"
      onChange={(e) => onChange(values.with(item + 1, e.target.value))}
    />
  )

  return (
    <div className="space-y-5">
      {chosen.length > 0 && (
        <ol ref={list} className="space-y-2">
          {chosen.map((item, i) => {
            const name = itemName(items[item])
            return (
              <li
                key={item}
                className={`border-brass bg-bar flex items-center gap-1 rounded-lg border-2 p-2 ${drag?.from === i ? 'relative z-10 shadow-xl shadow-black/50' : drag ? 'transition-transform' : ''}`}
                style={drag ? { transform: `translateY(${shift(i)}px)` } : undefined}
              >
                <span className="font-display text-brass w-7 shrink-0 text-center">{i + 1 + (drag ? position(i, drag) : 0)}</span>
                <span className={nameItems ? 'shrink-0' : 'min-w-0 flex-1 font-semibold'}>
                  <ItemContent item={items[item]} imageClass="h-14" />
                </span>
                {nameItems && nameField(item)}
                <button type="button" className={arrow} aria-label={`${name} früher`} disabled={disabled || i === 0} onClick={() => move(i, i - 1)}>
                  ↑
                </button>
                <button type="button" className={arrow} aria-label={`${name} später`} disabled={disabled || i === chosen.length - 1} onClick={() => move(i, i + 1)}>
                  ↓
                </button>
                <button type="button" className="btn size-11 shrink-0 p-0" aria-label={`${name} entfernen`} disabled={disabled} onClick={() => set(chosen.filter((c) => c !== item))}>
                  ✕
                </button>
                {/* Stays while disabled: the time may run out during a drag, which has to end properly. */}
                {chosen.length > 1 && (
                  <span
                    aria-hidden
                    title="Ziehen zum Verschieben"
                    className={`text-muted grid h-12 w-11 shrink-0 touch-none place-content-center text-3xl select-none ${disabled ? 'opacity-40' : 'cursor-grab active:cursor-grabbing'}`}
                    {...handle(i)}
                  >
                    ≡
                  </span>
                )}
              </li>
            )
          })}
        </ol>
      )}
      {open.length > 0 && (
        <div className="space-y-2">
          <p className="font-semibold">{nameItems ? 'Tippt die Bilder in der richtigen Reihenfolge an' : chosen.length === 0 ? 'Tippt an, was zuerst kommt' : 'Was kommt als Nächstes?'}</p>
          {open.map((item) => (
            <div key={item} className="flex items-center gap-2">
              <button
                type="button"
                className={`btn flex min-h-12 items-center gap-2 px-2 text-left ${nameItems ? 'shrink-0' : 'w-full'}`}
                aria-label={nameItems ? `${itemName(items[item])} einordnen` : undefined}
                disabled={disabled}
                onClick={() => set([...chosen, item])}
              >
                <Label>{items[item].label}</Label>
                <ItemContent item={items[item]} imageClass="h-14" />
              </button>
              {nameItems && nameField(item)}
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
