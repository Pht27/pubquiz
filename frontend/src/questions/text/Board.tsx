import type { Question } from '../../lib/types'

/** Without anything else on the screen, the fields themselves are the question. */
export const hasNothingToSee = ({ media, cloze, passage, hints }: Question) => media.length === 0 && !cloze && !passage && !hints

export function Board({ question }: { question: Question }) {
  if (!hasNothingToSee(question)) return null
  return (
    <ul className="grid grid-cols-2 gap-[2vh]">
      {question.fields.map((field, i) => (
        <li key={i} className="border-rail bg-bar flex items-center rounded-xl border-2 px-8 py-[2.4vh] text-4xl leading-tight font-bold">
          {field.label}
        </li>
      ))}
    </ul>
  )
}
