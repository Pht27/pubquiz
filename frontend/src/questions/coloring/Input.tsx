import { useState } from 'react'
import type { InputProps, QuestionWith } from '../types'
import { ColoringImage } from './ColoringImage'
import { ColorPicker } from './ColorPicker'

/** Tap an area, then pick its color; the picture shows the result right away. */
export function Input({ question: { coloring, fields }, values, disabled, onChange }: InputProps<QuestionWith<'coloring'>>) {
  const [active, setActive] = useState(0)
  const used = [...new Set(values.filter((v) => v && v !== values[active]))]
  const pick = (color: string) => onChange(values.with(active, color))

  return (
    <div className="space-y-4">
      <ColoringImage url={coloring} colors={values} className="h-[30dvh] rounded-xl p-3" onSelect={setActive} />
      <div className="flex flex-wrap gap-2" role="group" aria-label="Fläche wählen">
        {fields.map((field, i) => (
          <button
            key={i}
            type="button"
            aria-pressed={active === i}
            className={`btn flex items-center gap-2 px-3 ${active === i ? 'border-brass' : ''}`}
            onClick={() => setActive(i)}
          >
            <span
              aria-hidden
              className={`size-5 rounded-full border-2 ${values[i] ? 'border-cream' : 'border-muted border-dashed'}`}
              style={{ backgroundColor: values[i] || undefined }}
            />
            {field.label}
          </button>
        ))}
      </div>
      <ColorPicker key={active} color={values[active]} disabled={disabled} onChange={pick} />
      {used.length > 0 && (
        <div className="flex flex-wrap items-center gap-2">
          <span className="text-muted">Schon benutzt:</span>
          {used.map((color) => (
            <button
              key={color}
              type="button"
              disabled={disabled}
              aria-label={`Farbe ${color} übernehmen`}
              className="border-cream size-10 rounded-lg border-2"
              style={{ backgroundColor: color }}
              onClick={() => pick(color)}
            />
          ))}
        </div>
      )}
    </div>
  )
}
