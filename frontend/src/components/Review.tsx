import { useState, type ReactNode } from 'react'
import { formatSlot, itemsInOrder, parseIndexes } from '../lib/answers'
import { formatPoints } from '../lib/format'
import type { Answer, CategoryReview, Item, Ordering, Question } from '../lib/types'
import { JokerBadge } from './Standings'
import { ItemContent } from './Boards'
import { Cloze } from './Cloze'
import { ColoringImage, Swatch } from './Coloring'

/** Everything a team answered, per category, with solutions and points. */
export function Review({ categories, adjustment, jokerCategoryId }: {
  categories: CategoryReview[]
  adjustment: number
  jokerCategoryId: string | null
}) {
  return (
    <section className="space-y-3 pb-8">
      <h2 className="font-display text-2xl">Eure Auswertung</h2>
      {categories.map((review) => (
        <CategoryDetails key={review.category.id} {...review} isDoubled={review.category.id === jokerCategoryId} />
      ))}
      {adjustment !== 0 && (
        <p className="border-rail flex justify-between gap-4 rounded-xl border-2 p-4 font-semibold">
          Korrektur durch den Quizmaster
          <span className="shrink-0">{signed(adjustment)}</span>
        </p>
      )}
    </section>
  )
}

const signed = (points: number) => `${points < 0 ? '−' : '+'}${formatPoints(Math.abs(points))}`
const sum = (points: number[]) => points.reduce((total, p) => total + p, 0)
const pointsColor = (points: number, max: number) =>
  points >= max ? 'text-correct' : points > 0 ? 'text-brass' : 'text-wrong'

function CategoryDetails({ category, rawPoints, maxRawPoints, points, questions, isDoubled }: CategoryReview & { isDoubled: boolean }) {
  // Pictures and sounds load only once somebody wants to see them.
  const [open, setOpen] = useState(false)
  return (
    <details className="border-rail bg-bar rounded-xl border-2" onToggle={(e) => setOpen(e.currentTarget.open)}>
      <summary className="flex cursor-pointer items-center gap-3 p-4 text-lg font-bold">
        <span aria-hidden className={`text-brass transition-transform ${open ? 'rotate-90' : ''}`}>
          ▸
        </span>
        <span className="min-w-0 flex-1 break-words">
          {category.title}
          <span className="text-muted block text-base font-normal">
            {formatPoints(rawPoints)} von {formatPoints(maxRawPoints)} richtig
          </span>
        </span>
        {isDoubled && <JokerBadge />}
        <span className="shrink-0 tabular-nums">{signed(points)}</span>
      </summary>
      {open && (
        <ol>
          {questions.map(({ question, answer }, i) => (
            <li key={i} className="border-rail space-y-3 border-t-2 p-4">
              <p className="flex justify-between gap-4 font-bold">
                <span className="min-w-0 break-words">
                  Frage {i + 1}
                  {question.text && `: ${question.text}`}
                </span>
                <span className={`shrink-0 ${pointsColor(sum(answer.points), sum(question.fields.map((f) => f.points)))}`}>
                  {signed(sum(answer.points))}
                </span>
              </p>
              <QuestionContent question={question} />
              <Slots question={question} answer={answer} />
              {question.solutionText && <p>{question.solutionText}</p>}
              {question.solutionVideo && (
                <a className="text-brass inline-block py-1 underline" href={question.solutionVideo.url} target="_blank" rel="noreferrer">
                  Video ansehen
                </a>
              )}
            </li>
          ))}
        </ol>
      )}
    </details>
  )
}

/** Reminds of what was asked. */
function QuestionContent({ question }: { question: Question }) {
  // The solution may show the picture from the question again.
  const media = [...question.media, ...question.solutionMedia].filter((m, i, all) => all.findIndex((o) => o.url === m.url) === i)
  const images = media.filter((m) => m.type === 'image')
  return (
    <>
      {question.hints && (
        <ul className={question.hints.items.some((hint) => hint.images.length) ? 'flex flex-wrap gap-2' : 'text-muted list-disc pl-5'}>
          {question.hints.items.map((hint) => (
            <li key={hint.label}>
              <ItemContent item={hint} imageClass="h-20" />
            </li>
          ))}
        </ul>
      )}
      {images.length > 0 && (
        <div className="flex flex-wrap gap-2">
          {images.map((m) => (
            <img key={m.url} src={m.url} alt="" className="max-h-48 min-w-0 rounded-lg object-contain" />
          ))}
        </div>
      )}
      {media.map((m) =>
        m.type === 'audio' ? (
          <audio key={m.url} src={m.url} controls preload="none" className="w-full" />
        ) : m.type === 'video' ? (
          <video key={m.url} src={m.url} controls playsInline preload="none" className="w-full rounded-lg" />
        ) : null,
      )}
      {question.cloze && <Cloze text={question.cloze} fields={question.fields} />}
    </>
  )
}

function Slots({ question, answer }: { question: Question; answer: Answer }) {
  const { fields, matching, grouping, ordering, coloring } = question
  const { values, points } = answer
  const pick = (items: Item[], indexes: number[]) => indexes.flatMap((i) => items[i] ?? [])

  if (matching)
    return matching.prompts.map((prompt, i) => {
      const isFull = points[i] >= fields[i].points
      return (
        <Slot key={i} label={<ItemContent item={prompt} imageClass="h-12" />} points={points[i]} max={fields[i].points}>
          <Line label="Eure Antwort">
            <Items items={pick(matching.options, parseIndexes(values[i]))} />
          </Line>
          {!isFull && matching.solutions && (
            <Line label="Lösung">
              <Items items={pick(matching.options, matching.solutions[i])} />
            </Line>
          )}
        </Slot>
      )
    })

  if (grouping)
    return (
      <>
        {fields.map((field, i) => (
          <Slot key={i} label={field.label} points={points[i]} max={field.points}>
            <Line label="Eure Antwort">
              {i % 2 === 0 ? <Items items={pick(grouping.items, parseIndexes(values[i]))} /> : values[i].trim() || 'keine'}
            </Line>
          </Slot>
        ))}
        {/* Teams enter the groups in any order, so the solutions do not belong to single slots. */}
        <p className="font-semibold">Lösung</p>
        <ul className="space-y-3">
          {grouping.solutions?.map((group) => (
            <li key={group.title} className="space-y-1">
              <p className="flex items-center gap-3 font-bold">
                {group.image && <img src={group.image} alt="" className="h-16" />}
                {group.title}
              </p>
              <Items items={pick(grouping.items, group.items)} />
            </li>
          ))}
        </ul>
      </>
    )

  if (ordering) return <OrderingResult ordering={ordering} value={values[0]} />

  return (
    <>
      {coloring && (
        <div className="grid grid-cols-2 gap-3 text-center">
          {[
            { title: 'Euer Bild', colors: values },
            { title: 'Lösung', colors: fields.map((f) => f.solution) },
          ].map(({ title, colors }) => (
            <figure key={title} className="space-y-1">
              <ColoringImage url={coloring} colors={colors} className="h-36 rounded-lg p-2" />
              <figcaption className="text-muted">{title}</figcaption>
            </figure>
          ))}
        </div>
      )}
      {fields.map((field, i) => (
        <Slot key={i} label={field.label} points={points[i]} max={field.points}>
          <Line label="Eure Antwort">{coloring ? <Swatch color={values[i]} /> : formatSlot(question, i, values[i]) || 'keine'}</Line>
          {!question.anyOrder && points[i] < field.points && (
            <Line label="Lösung">{coloring ? <Swatch color={field.solution} /> : field.solution}</Line>
          )}
        </Slot>
      ))}
      {question.anyOrder && <Line label="Lösung">{fields.map((f) => f.solution).join(', ')}</Line>}
    </>
  )
}

/** The team's order, with those items marked that spoil it, and the right one. */
export function OrderingResult({ ordering, value }: { ordering: Ordering; value: string }) {
  const { items } = ordering
  const solution = ordering.solution ?? []
  const chosen = parseIndexes(value).filter((i) => items[i])
  const kept = itemsInOrder(chosen, solution)
  const list = (indexes: number[], color: (i: number) => string) => (
    <ol className="space-y-1">
      {indexes.map((i) => (
        <li key={i} className="flex justify-between gap-4">
          <span className={`min-w-0 font-semibold ${color(i)}`}>
            <ItemContent item={{ ...items[i], name: null }} imageClass="h-12" />
          </span>
          <span className="text-brass shrink-0 font-bold">{items[i].name}</span>
        </li>
      ))}
    </ol>
  )
  return (
    <>
      <p className="text-muted">Eure Reihenfolge{chosen.length === 0 && ': keine'}</p>
      {list(chosen, (i) => (kept.includes(i) ? 'text-correct' : 'text-wrong'))}
      {kept.length < items.length && (
        <>
          <p className="text-muted">Lösung</p>
          {list(solution, () => '')}
        </>
      )}
    </>
  )
}

function Slot({ label, points, max, children }: { label: ReactNode; points: number; max: number; children: ReactNode }) {
  return (
    <div className="border-rail flex justify-between gap-4 border-l-4 pl-3">
      <div className="min-w-0 space-y-1">
        <div className="text-muted">{label}</div>
        {children}
      </div>
      <span className={`shrink-0 font-bold ${pointsColor(points, max)}`}>{signed(points)}</span>
    </div>
  )
}

function Line({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
      <span>{label}:</span>
      <span className="min-w-0 font-bold break-words">{children}</span>
    </div>
  )
}

function Items({ items }: { items: Item[] }) {
  if (items.length === 0) return <>keine</>
  return (
    <span className="flex flex-wrap items-center gap-x-4 gap-y-2">
      {items.map((item) => (
        <ItemContent key={item.label} item={item} imageClass="h-10" />
      ))}
    </span>
  )
}
