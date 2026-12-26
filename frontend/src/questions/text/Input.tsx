import type { InputProps } from '../types'

export function Input({ question, values, disabled, onChange }: InputProps) {
  return question.fields.map((field, i) => (
    <label key={i} className="block space-y-2">
      <span className="font-semibold">{field.label}</span>
      <input
        className="field"
        value={values[i]}
        maxLength={300}
        inputMode={field.isNumber ? 'numeric' : undefined}
        disabled={disabled}
        autoComplete="off"
        autoCorrect="off"
        onChange={(e) => onChange(values.with(i, e.target.value))}
      />
    </label>
  ))
}
