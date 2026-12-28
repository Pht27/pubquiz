import { useState } from 'react'
import { parseIndexes } from '../../lib/answers'
import type { InputProps, QuestionWith } from '../types'
import { Chart } from './Chart'

/** Tap a slice, then its party; the chart takes on the color right away. */
export function Input({ question, values, disabled, onChange }: InputProps<QuestionWith<'parliament'>>) {
  const { fields, parliament } = question
  const [active, setActive] = useState(0)
  const chosen = values.map((value) => parseIndexes(value).at(0))

  const pick = (party: number) => {
    if (chosen[active] === party) return onChange(values.with(active, ''))
    // A party has only one slice, so it moves here if it was used before.
    const next = values.map((value, i) => (i === active ? String(party) : chosen[i] === party ? '' : value))
    onChange(next)
    const open = [...next.keys()].filter((i) => !next[i])
    setActive(open.find((i) => i > active) ?? open[0] ?? active)
  }

  return (
    <div className="space-y-4">
      <Chart question={question} chosen={chosen} active={disabled ? undefined : active} className="rounded-xl p-2" onSelect={setActive} />
      <div className="flex flex-wrap gap-2" role="group" aria-label="Tortenstück wählen">
        {fields.map((field, i) => (
          <button
            key={i}
            type="button"
            aria-pressed={active === i}
            className={`btn px-3 ${active === i ? 'border-brass' : ''}`}
            onClick={() => setActive(i)}
          >
            {field.label}
            <span className="text-muted block text-sm">{parliament.parties[chosen[i] ?? -1]?.name ?? 'offen'}</span>
          </button>
        ))}
      </div>
      <p className="text-lg">
        Wer hat <strong>{fields[active].label}</strong> der Sitze?
      </p>
      <div className="grid grid-cols-2 gap-2">
        {parliament.parties.map(({ name, color }, party) => {
          const slot = chosen.indexOf(party)
          return (
            <button
              key={name}
              type="button"
              disabled={disabled}
              aria-pressed={slot === active}
              className={`btn flex items-center gap-2 px-3 text-left ${slot === active ? 'border-brass' : ''} ${slot >= 0 && slot !== active ? 'opacity-50' : ''}`}
              onClick={() => pick(party)}
            >
              <span aria-hidden className="border-cream size-6 shrink-0 rounded-full border-2" style={{ backgroundColor: color }} />
              {name}
              {slot >= 0 && <span className="text-muted ml-auto text-sm">{fields[slot].label}</span>}
            </button>
          )
        })}
      </div>
    </div>
  )
}
