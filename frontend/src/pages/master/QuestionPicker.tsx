import type { Call } from '../../lib/hub'
import type { QuestionOptions } from '../../lib/types'

export function questionCountLabel({ questions }: QuestionOptions) {
  const total = questions.length
  const count = questions.filter((q) => q.selected).length
  if (count < total) return `${count} von ${total} Fragen`
  return total === 1 ? '1 Frage' : `Alle ${total} Fragen`
}

/** Chooses which questions of a category are played. */
export function QuestionPicker({ options, call }: { options: QuestionOptions; call: Call }) {
  const { categoryId, questions } = options
  const selectedCount = questions.filter((q) => q.selected).length

  return (
    <div className="border-rail space-y-2 border-t-2 p-3">
      <ul>
        {questions.map((question) => {
          const isLast = question.selected && selectedCount === 1
          return (
            <li key={question.key}>
              <label
                className={`hover:bg-bottle flex items-center gap-3 rounded-lg p-2 ${isLast ? '' : 'cursor-pointer'}`}
                title={isLast ? 'Mindestens eine Frage muss dabei sein.' : undefined}
              >
                <input
                  type="checkbox"
                  className="accent-brass size-5 shrink-0"
                  checked={question.selected}
                  disabled={isLast}
                  onChange={(e) => call('ToggleQuestion', categoryId, question.key, e.target.checked)}
                />
                {question.image && (
                  <img src={question.image} alt="" loading="lazy" className="h-10 w-14 shrink-0 rounded object-cover" />
                )}
                <span className={`min-w-0 flex-1 ${question.selected ? '' : 'opacity-60'}`}>
                  <span className="line-clamp-2 font-semibold break-words">{question.title}</span>
                  {question.detail && <span className="text-muted line-clamp-1 text-sm">{question.detail}</span>}
                </span>
              </label>
            </li>
          )
        })}
      </ul>
      {selectedCount < questions.length && (
        <button className="btn" onClick={() => call('SelectQuestions', categoryId, null)}>
          Alle auswählen
        </button>
      )}
    </div>
  )
}
