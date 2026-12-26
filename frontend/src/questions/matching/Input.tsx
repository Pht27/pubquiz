import { useState } from 'react'
import { ItemContent, Label } from '../../components/Item'
import { joinIndexes, parseIndexes } from '../../lib/answers'
import type { InputProps, QuestionWith } from '../types'

/** Tap a prompt, then the matching option(s). */
export function Input({ question, values, disabled, onChange }: InputProps<QuestionWith<'matching'>>) {
  const { prompts, options, counts } = question.matching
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
