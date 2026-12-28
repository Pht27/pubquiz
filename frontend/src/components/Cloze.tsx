import { parseCloze } from '../lib/cloze'
import type { Field, Question } from '../lib/types'

function Blank({ solution, placeholder, wide = false }: { solution: string | null; placeholder?: string; wide?: boolean }) {
  if (solution) return <mark className="bg-brass text-bottle rounded-sm px-[0.25em] font-bold">{solution}</mark>
  return (
    <span
      className={`border-bottle inline-block border-b-[0.08em] text-center leading-none font-bold ${wide ? 'min-w-[9em]' : 'min-w-[5em]'}`}
    >
      {placeholder ?? '?'}
    </span>
  )
}

/** A book page with gaps. Fields without a gap, like title and author, are left blank below the text. */
function Cloze({ text, fields }: { text: string; fields: Field[] }) {
  const parts = parseCloze(text)
  const gaps = new Set(parts.map((part) => part.gap).filter((gap) => gap !== null))
  const source = fields.filter((_, i) => !gaps.has(i))
  return (
    <figure className="bg-cream text-bottle font-book rounded-sm px-[1.4em] py-[1em] leading-[1.4] shadow-xl">
      <blockquote className="hyphens-auto whitespace-pre-line" lang="de">
        {parts.map((part, i) => (
          <span key={i}>
            {part.text}
            {part.gap !== null && (
              <Blank solution={fields[part.gap].solution} placeholder={gaps.size > 1 ? String(part.gap + 1) : undefined} />
            )}
          </span>
        ))}
      </blockquote>
      {source.length > 0 && (
        <figcaption className="border-bottle/30 mt-[0.8em] flex flex-wrap justify-end gap-x-[1.5em] gap-y-[0.3em] border-t pt-[0.6em]">
          {source.map((field) => (
            <span key={field.label}>
              {field.label}: <Blank solution={field.solution} wide />
            </span>
          ))}
        </figcaption>
      )}
    </figure>
  )
}

/** The text of a question as a book page: a cloze, or a passage and during the reveal the original next to it. */
export function QuestionPages({ question: { cloze, passage, original, fields } }: { question: Question }) {
  const text = cloze ?? passage
  if (!text) return null
  if (!original) return <Cloze text={text} fields={fields} />
  return (
    // Side by side if there is room, below each other on phones.
    <div className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,17em),1fr))] items-start gap-[1em]">
      <Cloze text={text} fields={fields} />
      <figure className="bg-cream text-bottle font-book rounded-sm px-[1.4em] py-[1em] leading-[1.4] shadow-xl">
        <figcaption className="mb-[0.4em] font-bold">Original</figcaption>
        <blockquote className="whitespace-pre-line">{original}</blockquote>
      </figure>
    </div>
  )
}
