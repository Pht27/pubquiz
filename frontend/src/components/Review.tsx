import { useState } from 'react'
import { formatPoints, signed, sum } from '../lib/format'
import type { Answer, CategoryReview, Question } from '../lib/types'
import { typeOf } from '../questions'
import { pointsColor } from '../questions/shared/points'
import { Cloze } from './Cloze'
import { HintList } from './Hints'
import { JokerBadge } from './Standings'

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
              <QuestionReview question={question} answer={answer} />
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
        <HintList hints={question.hints} imageClass="h-20" textClass="text-muted list-disc pl-5" />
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

function QuestionReview({ question, answer }: { question: Question; answer: Answer }) {
  const { Review: Slots } = typeOf(question)
  return <Slots question={question} answer={answer} />
}
