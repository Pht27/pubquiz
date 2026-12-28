import { useState } from 'react'
import { ItemContent, itemName } from '../../components/Item'
import { joinIndexes, parseIndexes } from '../../lib/answers'
import type { InputProps, QuestionWith } from '../types'

const GROUP_COLORS = ['bg-brass', 'bg-correct', 'bg-wrong', 'bg-cream', 'bg-muted']

/** Pick a group, then tap its items. Slots: items and title of each group in turn. */
export function Input({ question, values, disabled, onChange }: InputProps<QuestionWith<'grouping'>>) {
  const { items, groupCount, groupSize, titleLabel, titleOptions } = question.grouping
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

  /** A title belongs to one group at most, too. Choosing it again takes it back. */
  const chooseTitle = (title: string) =>
    onChange(
      values.map((value, slot) => {
        if (slot % 2 === 0) return value
        if (slot === active * 2 + 1) return value === title ? '' : title
        return value === title ? '' : value
      }),
    )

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
                aria-label={`${itemName(item)}${group >= 0 ? `, Gruppe ${group + 1}` : ''}`}
                className={`grid h-full min-h-20 w-full place-content-center rounded-lg border-2 p-1 text-center font-bold [&>span]:justify-center ${group >= 0 ? `${color(group)} text-bottle border-transparent` : 'border-rail bg-bar'}`}
                onClick={() => toggle(i)}
              >
                {!item.text && !item.alt && <span className="text-sm">{item.label}</span>}
                <ItemContent item={item} imageClass="h-16" />
                {group >= 0 && <span className="text-sm font-semibold">Gruppe {group + 1}</span>}
              </button>
            </li>
          )
        })}
      </ul>
      {titleOptions && (
        <div className="space-y-2">
          <p className="font-semibold">
            {titleLabel ?? 'Gemeinsamkeit'} von Gruppe {active + 1}
          </p>
          <div className="grid grid-cols-2 gap-2">
            {titleOptions.map(({ title, image }) => {
              const group = groups.findIndex((g) => values[g * 2 + 1] === title)
              return (
                <button
                  key={title}
                  type="button"
                  disabled={disabled}
                  aria-pressed={group === active}
                  className={`flex min-h-16 flex-col items-center justify-center gap-1 rounded-lg border-2 p-2 text-center font-bold ${group >= 0 ? `${color(group)} text-bottle border-transparent` : 'border-rail bg-bar'}`}
                  onClick={() => chooseTitle(title)}
                >
                  {image && <img src={image} alt={title} className="h-14 rounded-sm" />}
                  {!image && title}
                  {group >= 0 && <span className="text-sm font-semibold">Gruppe {group + 1}</span>}
                </button>
              )
            })}
          </div>
        </div>
      )}
      {!titleOptions && groups.map((g) => (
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
