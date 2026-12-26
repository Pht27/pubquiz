import { useState } from 'react'
import { joinIndexes, parseIndexes } from '../lib/answers'
import type { Grouping, Matching, Ordering } from '../lib/types'
import { ItemContent, Label } from './Boards'

interface Props {
  values: string[]
  disabled: boolean
  onChange: (values: string[]) => void
}

/** Tap a prompt, then the matching option(s). */
export function MatchingInput({ matching, values, disabled, onChange }: Props & { matching: Matching }) {
  const { prompts, options, counts } = matching
  const [open, setOpen] = useState<number | null>(null)
  const chosen = values.map(parseIndexes)

  const toggle = (prompt: number, option: number) => {
    const current = chosen[prompt]
    const next = current.includes(option)
      ? current.filter((o) => o !== option)
      : [...current, option].slice(-counts[prompt])
    onChange(values.with(prompt, joinIndexes(next)))
    if (next.length === counts[prompt]) setOpen(null)
  }

  return (
    <ul className="space-y-3">
      {prompts.map((prompt, i) => (
        <li key={prompt.label} className={`bg-bar rounded-lg border-2 ${open === i ? 'border-brass' : 'border-rail'}`}>
          <button
            type="button"
            disabled={disabled}
            aria-expanded={open === i}
            className="w-full space-y-2 p-3 text-left"
            onClick={() => setOpen(open === i ? null : i)}
          >
            <span className="flex items-center gap-2 text-lg">
              <Label>{prompt.label}</Label>
              <ItemContent item={prompt} imageClass={prompts.length <= 3 ? 'h-28' : 'h-14'} />
            </span>
            {chosen[i].map((option) => (
              <span key={option} className="flex items-center gap-2 pl-6 font-bold">
                <Label>{options[option].label}</Label>
                <ItemContent item={options[option]} imageClass="h-8" />
              </span>
            ))}
            {chosen[i].length < counts[i] && (
              <span className="text-muted block pl-8">
                {counts[i] > 1 ? `Noch ${counts[i] - chosen[i].length} auswählen` : 'Tippen zum Auswählen'}
              </span>
            )}
          </button>
          {open === i && !disabled && (
            <ul className="border-rail space-y-2 border-t-2 p-3">
              {options.map((option, o) => {
                const usedBy = prompts.filter((_, p) => p !== i && chosen[p].includes(o)).map((p) => p.label)
                const selected = chosen[i].includes(o)
                return (
                  <li key={option.label}>
                    <button
                      type="button"
                      aria-pressed={selected}
                      className={`btn bg-bottle flex w-full items-center gap-2 px-2 text-left ${selected ? 'border-brass' : ''} ${usedBy.length ? 'opacity-50' : ''}`}
                      onClick={() => toggle(i, o)}
                    >
                      <Label>{option.label}</Label>
                      <ItemContent item={option} imageClass={option.images.length > 1 ? 'h-7' : 'h-14'} />
                      {usedBy.length > 0 && <span className="text-muted ml-auto shrink-0 text-sm">bei {usedBy.join(', ')}</span>}
                    </button>
                  </li>
                )
              })}
            </ul>
          )}
        </li>
      ))}
    </ul>
  )
}

/** Tap the items one after the other; those already in line can still be moved. The only slot lists them in order. */
export function OrderingInput({ ordering, values, disabled, onChange }: Props & { ordering: Ordering }) {
  const { items } = ordering
  const chosen = parseIndexes(values[0])
  const open = items.map((_, i) => i).filter((i) => !chosen.includes(i))
  const set = (next: number[]) => onChange([next.join(',')])
  const swap = (a: number, b: number) => set(chosen.with(a, chosen[b]).with(b, chosen[a]))

  return (
    <div className="space-y-5">
      {chosen.length > 0 && (
        <ol className="space-y-2">
          {chosen.map((item, i) => {
            const name = items[item].text ?? `Bild ${items[item].label}`
            return (
              <li key={item} className="border-brass bg-bar flex items-center gap-1 rounded-lg border-2 p-2">
                <span className="font-display text-brass w-7 shrink-0 text-center">{i + 1}</span>
                <span className="min-w-0 flex-1 font-semibold">
                  <ItemContent item={items[item]} imageClass="h-14" />
                </span>
                <button type="button" className="btn size-11 shrink-0 p-0" aria-label={`${name} früher`} disabled={disabled || i === 0} onClick={() => swap(i, i - 1)}>
                  ↑
                </button>
                <button type="button" className="btn size-11 shrink-0 p-0" aria-label={`${name} später`} disabled={disabled || i === chosen.length - 1} onClick={() => swap(i, i + 1)}>
                  ↓
                </button>
                <button type="button" className="btn size-11 shrink-0 p-0" aria-label={`${name} entfernen`} disabled={disabled} onClick={() => set(chosen.filter((c) => c !== item))}>
                  ✕
                </button>
              </li>
            )
          })}
        </ol>
      )}
      {open.length > 0 && (
        <div className="space-y-2">
          <p className="font-semibold">{chosen.length === 0 ? 'Tippt an, was zuerst kam' : 'Was kam als Nächstes?'}</p>
          {open.map((item) => (
            <button key={item} type="button" className="btn flex min-h-12 w-full items-center gap-2 px-2 text-left" disabled={disabled} onClick={() => set([...chosen, item])}>
              <Label>{items[item].label}</Label>
              <ItemContent item={items[item]} imageClass="h-14" />
            </button>
          ))}
        </div>
      )}
    </div>
  )
}

const GROUP_COLORS = ['bg-brass', 'bg-correct', 'bg-wrong', 'bg-cream', 'bg-muted']

/** Pick a group, then tap its items. Slots: items and title of each group in turn. */
export function GroupingInput({ grouping, values, disabled, onChange }: Props & { grouping: Grouping }) {
  const { items, groupCount, groupSize, titleLabel } = grouping
  const [active, setActive] = useState(0)
  const groups = Array.from({ length: groupCount }, (_, g) => g)
  const members = groups.map((g) => parseIndexes(values[g * 2]))
  const color = (group: number) => GROUP_COLORS[group % GROUP_COLORS.length]

  const isFull = members[active].length >= groupSize

  const toggle = (item: number) => {
    const wasActive = members[active].includes(item)
    if (!wasActive && isFull) return
    const next = [...values]
    // An item belongs to one group at most.
    for (const g of groups) next[g * 2] = joinIndexes(members[g].filter((i) => i !== item))
    if (!wasActive) next[active * 2] = joinIndexes([...members[active], item])
    onChange(next)
  }

  return (
    <div className="space-y-5">
      <div className="flex gap-2" role="group" aria-label="Gruppe wählen">
        {groups.map((g) => (
          <button
            key={g}
            type="button"
            disabled={disabled}
            aria-pressed={active === g}
            className={`btn flex-1 px-1 ${active === g ? `${color(g)} text-bottle border-transparent` : ''}`}
            onClick={() => setActive(g)}
          >
            Gruppe {g + 1}
            <span className="block text-sm font-normal">
              {members[g].length} von {groupSize}
            </span>
          </button>
        ))}
      </div>
      <ul className="grid grid-cols-3 gap-2">
        {items.map((item, i) => {
          const group = members.findIndex((m) => m.includes(i))
          const isBlocked = isFull && group !== active
          return (
            <li key={item.label}>
              <button
                type="button"
                disabled={disabled || isBlocked}
                aria-label={`${item.text ?? `Bild ${item.label}`}${group >= 0 ? `, Gruppe ${group + 1}` : ''}`}
                className={`grid h-full min-h-20 w-full place-content-center rounded-lg border-2 p-1 text-center font-bold ${group >= 0 ? `${color(group)} text-bottle border-transparent` : 'border-rail bg-bar'}`}
                onClick={() => toggle(i)}
              >
                {!item.text && <span className="text-sm">{item.label}</span>}
                <ItemContent item={item} imageClass="h-16" />
                {group >= 0 && <span className="text-sm font-semibold">Gruppe {group + 1}</span>}
              </button>
            </li>
          )
        })}
      </ul>
      {groups.map((g) => (
        <label key={g} className="block space-y-2">
          <span className="font-semibold">{titleLabel ? `${titleLabel} von Gruppe ${g + 1}` : `Was verbindet Gruppe ${g + 1}?`}</span>
          <input
            className="field"
            value={values[g * 2 + 1]}
            maxLength={300}
            disabled={disabled}
            autoComplete="off"
            onChange={(e) => onChange(values.with(g * 2 + 1, e.target.value))}
          />
        </label>
      ))}
    </div>
  )
}
