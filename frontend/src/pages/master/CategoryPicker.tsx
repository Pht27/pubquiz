import { useState } from 'react'
import type { Call } from '../../lib/hub'
import type { ReceivedView } from '../../lib/useQuiz'
import { QuestionPicker, questionCountLabel } from './QuestionPicker'

/** Chooses the categories: in playing order, or those that teams may pick from. */
export function CategoryPicker({ view, call }: { view: ReceivedView; call: Call }) {
  const [openId, setOpenId] = useState<string | null>(null)
  const { teamsPick } = view
  const { catalog, options, settledCount } = view.master!
  const isRunning = view.phase !== 'lobby'
  const isPicking = view.phase === 'picking'
  const all = view.categories.map((c) => c.id)
  const played = all.slice(0, settledCount)
  const selected = all.slice(played.length)
  const set = (ids: string[]) => call('SetCategories', [...played, ...ids])
  const swap = (a: number, b: number) => set(selected.with(a, selected[b]).with(b, selected[a]))
  const available = catalog.filter((c) => !all.includes(c.id))
  const title = (id: string) => catalog.find((c) => c.id === id)!.title

  return (
    <>
      <section className="space-y-3">
        <h2 className={isRunning ? 'text-xl font-bold' : 'font-display text-3xl'}>
          {teamsPick ? 'Pool' : isRunning ? 'So geht es weiter' : 'Ablauf'}
        </h2>
        {selected.length === 0 && <p className="text-muted text-lg">{isRunning ? 'Keine weitere Kategorie.' : 'Keine Kategorie ausgewählt.'}</p>}
        {teamsPick && (
          <p className="text-muted">
            {isPicking
              ? 'Das Team sieht nur die ausgelosten Kategorien. Entfernst du eine davon, wird eine andere ausgelost.'
              : isRunning
                ? 'Mit „Spielen“ legst du die nächste Kategorie selbst fest, ohne dass ausgelost wird.'
                : 'Nach der ersten Kategorie werden vor jeder Runde drei ausgelost, und das letzte Team wählt eine davon.'}
          </p>
        )}
        <ol className="space-y-2">
          {selected.map((id, i) => {
            const questions = options.find((o) => o.categoryId === id)!
            const isOpen = openId === id
            return (
              <li key={id} className="border-rail bg-bar rounded-lg border-2">
                <div className="flex flex-wrap items-center justify-end gap-2 p-2">
                  <button
                    className="hover:text-brass flex min-w-40 flex-1 items-center gap-3 rounded px-2 py-1 text-left"
                    aria-expanded={isOpen}
                    onClick={() => setOpenId(isOpen ? null : id)}
                  >
                    {!teamsPick && <span className="text-brass w-5 shrink-0 font-bold">{played.length + i + 1}</span>}
                    <span className="flex-1">
                      <span className="block text-lg leading-tight font-semibold">{title(id)}</span>
                      <span className={questions.questions.some((q) => !q.selected) ? 'text-brass' : 'text-muted'}>{questionCountLabel(questions)}</span>
                    </span>
                    <span aria-hidden className={`text-muted transition-transform ${isOpen ? 'rotate-180' : ''}`}>
                      ▾
                    </span>
                  </button>
                  <div className="flex items-center gap-2">
                    {isPicking && view.pickOptions.includes(id) && <span className="text-brass font-semibold">ausgelost</span>}
                    {isRunning && (
                      <button className="btn" onClick={() => call('PickCategory', view.step, id)}>
                        Spielen
                      </button>
                    )}
                    {!teamsPick && (
                      <>
                        <button className="btn px-3" aria-label={`${title(id)} nach oben`} disabled={i === 0} onClick={() => swap(i, i - 1)}>
                          ↑
                        </button>
                        <button
                          className="btn px-3"
                          aria-label={`${title(id)} nach unten`}
                          disabled={i === selected.length - 1}
                          onClick={() => swap(i, i + 1)}
                        >
                          ↓
                        </button>
                      </>
                    )}
                    <button className="btn px-3" aria-label={`${title(id)} entfernen`} onClick={() => set(selected.filter((s) => s !== id))}>
                      ✕
                    </button>
                  </div>
                </div>
                {isOpen && <QuestionPicker options={questions} call={call} />}
              </li>
            )
          })}
        </ol>
      </section>
      {available.length > 0 && (
        <section className="space-y-3">
          <h2 className="text-xl font-bold">Kategorie hinzufügen</h2>
          <div className="flex flex-wrap gap-2">
            {available.map((c) => (
              <button key={c.id} className="btn" onClick={() => set([...selected, c.id])}>
                + {c.title} <span className="text-muted font-normal">({c.questionCount})</span>
              </button>
            ))}
            {available.length > 1 && (
              <button className="btn" onClick={() => set([...selected, ...available.map((c) => c.id)])}>
                Alle hinzufügen
              </button>
            )}
          </div>
        </section>
      )}
    </>
  )
}
