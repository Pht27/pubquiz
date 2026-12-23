import { Fragment } from 'react'
import type { Field } from '../lib/types'

/** Text with numbered gaps; shows the solutions in the gaps once they are known. */
export function Cloze({ text, fields }: { text: string; fields: Field[] }) {
  return (
    <p className="leading-relaxed">
      {text.split('___').map((part, i) => (
        <Fragment key={i}>
          {i > 0 && (
            <span className="border-brass text-brass inline-block min-w-[4ch] border-b-4 px-2 text-center font-bold">
              {fields[i - 1].solution ?? i}
            </span>
          )}
          {part}
        </Fragment>
      ))}
    </p>
  )
}
