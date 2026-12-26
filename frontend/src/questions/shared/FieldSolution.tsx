import type { ReactNode } from 'react'
import type { Field } from '../../lib/types'

export function FieldSolution({ field, children = field.solution }: { field: Field; children?: ReactNode }) {
  return (
    <p>
      <span className="text-muted">
        {field.label}
        {field.solution && ': '}
      </span>
      <strong className="text-lg">{children}</strong>
    </p>
  )
}
