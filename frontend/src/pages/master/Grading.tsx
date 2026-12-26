import { Cloze } from '../../components/Cloze'
import { formatPoints } from '../../lib/format'
import type { Call } from '../../lib/hub'
import type { Answer, Field, Question } from '../../lib/types'
import type { ReceivedView } from '../../lib/useQuiz'
import { typeOf } from '../../questions'

/** Half points where they can occur or for single-point answers, otherwise whole steps. */
function pointSteps({ points: max, isNumber }: Field) {
  if (max <= 1) return [0, max / 2, max]
  const step = isNumber ? 0.5 : 1
  return [...Array.from({ length: Math.ceil(max / step) }, (_, i) => i * step), max]
}

interface GradingProps {
  view: ReceivedView
  questionIndex: number
  question: Question
  answers: Answer[]
  call: Call
}

export function Grading({ view, questionIndex, question, answers, call }: GradingProps) {
  const { Overview, Thumbnail, SlotSolution, SlotAnswer } = typeOf(question)
  const grade = (teamId: string, field: number, points: number) =>
    call('Grade', teamId, view.category!.id, questionIndex, field, points)

  return (
    <section className="border-rail space-y-4 rounded-xl border-2 p-4">
      <div className="flex gap-4">
        <div className="min-w-0 flex-1 space-y-1">
          <h3 className="text-muted font-semibold">
            Frage {questionIndex + 1}
            {question.text && `: ${question.text}`}
          </h3>
          {question.cloze && <Cloze text={question.cloze} fields={question.fields} />}
          {Overview && <Overview question={question} />}
          {question.note && <p className="text-brass">{question.note}</p>}
        </div>
        {question.media
          .filter((m) => m.type === 'image')
          .map((m) => (
            <img key={m.url} src={m.url} alt="" className="h-24 rounded-lg" />
          ))}
        {Thumbnail && <Thumbnail question={question} />}
      </div>
      {question.fields.map((field, i) => (
        <div key={i} className="space-y-2">
          <SlotSolution question={question} slot={i} />
          {answers.map((answer) => (
            <div key={answer.teamId} className="bg-bar flex flex-wrap items-center gap-x-4 gap-y-2 rounded-lg p-2 pl-3">
              <span className="text-muted w-32 truncate">{view.teams.find((t) => t.id === answer.teamId)?.name}</span>
              <span className="min-w-32 flex-1 font-semibold break-words">
                {answer.values[i].trim() ? (
                  <SlotAnswer question={question} slot={i} value={answer.values[i]} />
                ) : (
                  <span className="text-muted font-normal">keine Antwort</span>
                )}
              </span>
              <div className="flex gap-1" role="group" aria-label="Punkte">
                {pointSteps(field).map((points) => (
                  <button
                    key={points}
                    aria-pressed={answer.points[i] === points}
                    className={`btn min-w-12 px-3 ${answer.points[i] === points ? (points > 0 ? 'border-correct bg-correct text-bottle' : 'border-wrong bg-wrong text-bottle') : ''}`}
                    onClick={() => grade(answer.teamId, i, points)}
                  >
                    {formatPoints(points)}
                  </button>
                ))}
              </div>
            </div>
          ))}
        </div>
      ))}
    </section>
  )
}
