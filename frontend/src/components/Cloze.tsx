import type { Field } from '../lib/types'

/** Splits at the gaps; "___" stands for the next field, "___1" for the first. Mirrors Question.Gaps in the backend. */
function parseCloze(text: string) {
  let next = 0
  return [...text.matchAll(/([\s\S]*?)(?:___(\d)?|$)/g)]
    .filter((match) => match[0])
    .map((match) => ({
      text: match[1],
      gap: !match[0].slice(match[1].length) ? null : match[2] ? Number(match[2]) - 1 : next++,
    }))
}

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
export function Cloze({ text, fields }: { text: string; fields: Field[] }) {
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
