import { useState } from 'react'
import { Link } from 'react-router-dom'
import { GroupingBoard, ItemContent, Label } from '../components/Boards'
import { Cloze } from '../components/Cloze'
import { ColoringImage, Swatch } from '../components/Coloring'
import { Countdown } from '../components/Countdown'
import { ErrorBoundary } from '../components/ErrorBoundary'
import { QuestionPicker, questionCountLabel } from '../components/QuestionPicker'
import { JokerBadge } from '../components/Standings'
import { ErrorMessage, Loading, Offline } from '../components/Status'
import { Templates } from '../components/Templates'
import { formatSlot } from '../lib/answers'
import { formatPoints, roundLabel } from '../lib/format'
import { revealMedia } from '../lib/media'
import type { Answer, Field, Matching, Question, Sound, Team } from '../lib/types'
import { useQuizCode } from '../lib/useQuizCode'
import { useQuiz, type Call, type ReceivedView } from '../lib/useQuiz'

export function MasterPage() {
  const code = useQuizCode()
  const { view, gone, connected, error, clearError, call } = useQuiz(code, 'master')
  if (gone || !view?.master) return <Loading gone={gone} />

  const deleteQuiz = () => {
    if (confirm(`Quiz ${code} mit allen Teams, Antworten und Punkten löschen?`)) void call('DeleteQuiz')
  }

  return (
    <div className="mx-auto max-w-6xl p-5 pb-32">
      <Offline connected={connected} />
      <ErrorMessage error={error} onClose={clearError} />
      <header className="mb-6 flex flex-wrap items-center justify-between gap-4">
        <h1 className="font-display text-brass text-3xl">Quiz {code}</h1>
        <div className="flex flex-wrap gap-2">
          <a className="btn" href={`/${code}/leinwand`} target="_blank" rel="noreferrer">
            Leinwand öffnen
          </a>
          <Link className="btn" to="/">
            Alle Quizze
          </Link>
          <button className="btn" onClick={deleteQuiz}>
            Löschen
          </button>
        </div>
      </header>
      <div className="grid items-start gap-6 lg:grid-cols-[1fr_20rem]">
        <main className="space-y-6">
          <ErrorBoundary key={view.step}>
            <MasterContent view={view} call={call} />
          </ErrorBoundary>
        </main>
        <aside className="space-y-6">
          <Teams teams={view.teams} categoryId={view.category?.id} showAnswered={view.phase === 'question'} call={call} />
          <Soundboard playing={view.soundCommand?.sound ?? null} call={call} />
          {view.phase !== 'lobby' && view.plannedCount > 0 && <Jump view={view} call={call} />}
        </aside>
      </div>
      <nav className="border-rail bg-bottle fixed inset-x-0 bottom-0 z-10 border-t-2 p-4">
        <div className="mx-auto flex max-w-6xl justify-between gap-4">
          <button className="btn" disabled={!connected || view.phase === 'lobby'} onClick={() => call('Previous', view.step)}>
            Zurück
          </button>
          <button
            className="btn-primary"
            disabled={!connected || view.phase === 'final' || view.phase === 'picking' || view.categories.length === 0}
            onClick={() => call('Next', view.step)}
          >
            {nextLabel(view)}
          </button>
        </div>
      </nav>
    </div>
  )
}

function nextLabel(view: ReceivedView) {
  const isLastQuestion = view.questionIndex + 1 === view.category?.questionCount
  switch (view.phase) {
    case 'lobby':
      return view.categories.length === 0 ? 'Erst Kategorien wählen' : 'Quiz starten'
    case 'rules':
      return 'Weiter: Frage 1'
    case 'question':
      return isLastQuestion ? 'Weiter: Bewertung' : `Weiter: Frage ${view.questionIndex + 2}`
    case 'grading':
      return 'Bewertung fertig: Auflösung'
    case 'reveal':
      return isLastQuestion ? 'Weiter: Zwischenstand' : `Weiter: Auflösung ${view.questionIndex + 2}`
    case 'standings':
      if (view.categoryIndex + 1 === view.plannedCount && view.plannedCount < view.roundCount) return 'Weiter: Kategorie wählen'
      return view.categoryIndex + 1 < view.plannedCount
        ? `Weiter: ${view.categories[view.categoryIndex + 1].title}`
        : 'Weiter: Siegerehrung'
    case 'picking':
      return 'Kategorie wird gewählt …'
    case 'final':
      return 'Quiz beendet'
  }
}

function MasterContent({ view, call }: { view: ReceivedView; call: Call }) {
  const { category, master } = view
  const heading = (text: string) => (
    <div>
      <p className="text-muted font-semibold">
        {roundLabel(view)}
        {category && `: ${category.title}`}
      </p>
      <h2 className="font-display text-3xl">{text}</h2>
    </div>
  )

  switch (view.phase) {
    case 'lobby':
      return (
        <>
          <Templates canSave={view.categories.length > 0} call={call} />
          <label className="border-rail flex cursor-pointer items-center gap-3 rounded-xl border-2 p-4 text-lg font-semibold">
            <input
              type="checkbox"
              className="accent-brass size-5"
              checked={view.teamsPick}
              onChange={(e) => call('SetTeamsPick', e.target.checked)}
            />
            Das letzte Team wählt die nächste Kategorie, die erste wird ausgelost
          </label>
          <Rounds view={view} call={call} />
          <CategoryPicker view={view} call={call} />
        </>
      )
    case 'picking': {
      const picker = view.teams.find((t) => t.id === view.pickerId)
      return (
        <>
          {heading(picker ? `${picker.name} wählt` : 'Wähle die nächste Kategorie')}
          <Rounds view={view} call={call} />
          <CategoryPicker view={view} call={call} />
          {view.plannedCount > 0 && (
            <button className="btn" onClick={() => confirm('Keine weitere Kategorie spielen?') && call('Finish')}>
              Zur Siegerehrung
            </button>
          )}
        </>
      )
    }
    case 'rules':
      return (
        <>
          {heading('Regeln')}
          <ul className="list-disc space-y-1 pl-5 text-lg">
            {category!.rules.map((rule) => (
              <li key={rule}>{rule}</li>
            ))}
          </ul>
          {view.teams.some((t) => t.jokerAvailable) && (
            <p className="text-brass">Lass den Teams kurz Zeit für ihren Joker. Ab Frage 1 geht er für diese Kategorie nicht mehr.</p>
          )}
        </>
      )
    case 'question':
    case 'reveal': {
      const entry = master!.grading[view.questionIndex]
      const isQuestion = view.phase === 'question'
      return (
        <>
          {heading(`${isQuestion ? 'Frage' : 'Auflösung'} ${view.questionIndex + 1} von ${category!.questionCount}`)}
          {isQuestion && <TimerControls view={view} call={call} />}
          {isQuestion && <HintControls question={entry.question} call={call} />}
          <MediaControls question={entry.question} isReveal={!isQuestion} call={call} />
          <Grading view={view} {...entry} call={call} />
        </>
      )
    }
    case 'grading':
      return (
        <>
          {heading('Bewertung')}
          <p className="text-muted">Die App hat Punkte vorgeschlagen. Ändere, was nicht passt.</p>
          {master!.grading.map((entry) => (
            <Grading key={entry.questionIndex} view={view} {...entry} call={call} />
          ))}
        </>
      )
    case 'standings':
      return (
        <>
          {heading('Zwischenstand')}
          <Rounds view={view} call={call} />
        </>
      )
    case 'final':
      return heading('Siegerehrung')
  }
}

/** If teams pick, how many categories of the pool are played. */
function Rounds({ view, call }: { view: ReceivedView; call: Call }) {
  const { roundCount, plannedCount, phase } = view
  const pool = view.categories.length
  if (!view.teamsPick || pool === 0) return null
  // Rounds that are over or being picked cannot be taken back.
  const min = Math.max(1, plannedCount + (phase === 'picking' ? 1 : 0))
  return (
    <label className="border-rail flex flex-wrap items-center gap-3 rounded-xl border-2 p-4 text-lg font-semibold">
      Gespielt werden
      <select
        className="border-rail bg-bar rounded-lg border-2 px-3 py-2"
        value={roundCount}
        onChange={(e) => call('SetRounds', Number(e.target.value) === pool ? null : Number(e.target.value))}
      >
        {Array.from({ length: Math.max(0, pool - min + 1) }, (_, i) => min + i).map((n) => (
          <option key={n} value={n}>
            {n === pool ? `alle (${n})` : n}
          </option>
        ))}
      </select>
      von {pool} {pool === 1 ? 'Kategorie' : 'Kategorien'} im Pool
    </label>
  )
}

/** Chooses the categories: in playing order, or those that teams may pick from. */
function CategoryPicker({ view, call }: { view: ReceivedView; call: Call }) {
  const [openId, setOpenId] = useState<string | null>(null)
  const { teamsPick } = view
  const { catalog, options } = view.master!
  const isPicking = view.phase === 'picking'
  const all = view.categories.map((c) => c.id)
  const played = isPicking ? all.slice(0, view.plannedCount) : []
  const selected = all.slice(played.length)
  const set = (ids: string[]) => call('SetCategories', [...played, ...ids])
  const swap = (a: number, b: number) => set(selected.with(a, selected[b]).with(b, selected[a]))
  const available = catalog.filter((c) => !all.includes(c.id))
  const title = (id: string) => catalog.find((c) => c.id === id)!.title

  return (
    <>
      <section className="space-y-3">
        <h2 className={isPicking ? 'text-xl font-bold' : 'font-display text-3xl'}>{teamsPick ? 'Pool' : 'Ablauf'}</h2>
        {selected.length === 0 && <p className="text-muted text-lg">Keine Kategorie ausgewählt.</p>}
        {teamsPick && (
          <p className="text-muted">
            {isPicking
              ? 'Das Team sieht nur die ausgelosten Kategorien. Entfernst du eine davon, wird eine andere ausgelost.'
              : 'Die erste Kategorie wird ausgelost. Danach werden vor jeder Runde zwei ausgelost, und das letzte Team wählt eine davon.'}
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
                    {!teamsPick && <span className="text-brass w-5 shrink-0 font-bold">{i + 1}</span>}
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
                    {isPicking && (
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

function TimerControls({ view, call }: { view: ReceivedView; call: Call }) {
  return (
    <section className="space-y-3">
      <Countdown view={view} />
      <div className="flex flex-wrap items-center gap-2">
        {!view.timer && view.inputOpen && (
          <button className="btn-primary" onClick={() => call('StartTimer')}>
            Timer starten
          </button>
        )}
        {(view.timer || !view.inputOpen) && (
          <button className="btn" onClick={() => call('ExtendTimer', 30)}>
            +30 Sekunden
          </button>
        )}
        {view.inputOpen ? (
          <button className="btn" onClick={() => call('LockInput')}>
            Eingabe schließen
          </button>
        ) : (
          <span className="font-semibold">Eingabe geschlossen</span>
        )}
      </div>
    </section>
  )
}

function HintControls({ question, call }: { question: Question; call: Call }) {
  const [busy, setBusy] = useState(false)
  if (!question.hints) return null
  const { items, shown, total, auto } = question.hints
  const showNext = async () => {
    setBusy(true)
    await call('ShowNextHint')
    setBusy(false)
  }
  return (
    <div className="flex flex-wrap items-center gap-3">
      <button className="btn" disabled={busy || shown >= total} onClick={showNext}>
        Nächsten Hinweis aufdecken
      </button>
      <span className="flex items-center gap-2">
        Hinweis {shown} von {total}: <ItemContent item={items[shown - 1]} imageClass="h-14" />
      </span>
      {auto && shown < total && <span className="text-muted">Kommt sonst von selbst, wenn der Timer abläuft.</span>}
    </div>
  )
}

function MediaControls({ question, isReveal, call }: { question: Question; isReveal: boolean; call: Call }) {
  const video = isReveal ? question.solutionVideo : null
  const media = isReveal ? revealMedia(question) : question.media
  if (!video && !media.some((m) => m.type !== 'image')) return null
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="font-semibold">{video ? 'YouTube auf der Leinwand:' : 'Auf der Leinwand:'}</span>
      <button className="btn" onClick={() => call('ControlMedia', 'play')}>
        Abspielen
      </button>
      <button className="btn" onClick={() => call('ControlMedia', 'pause')}>
        Pause
      </button>
      <button className="btn" onClick={() => call('ControlMedia', 'restart')}>
        Von vorn
      </button>
      {video && (
        <a className="text-brass font-semibold underline" href={video.url} target="_blank" rel="noreferrer">
          In neuem Tab öffnen
        </a>
      )}
    </div>
  )
}

/** Half points where they can occur or for single-point answers, otherwise whole steps. */
function pointSteps({ points: max, isNumber }: Field) {
  if (max <= 1) return [0, max / 2, max]
  const step = isNumber ? 0.5 : 1
  return [...Array.from({ length: Math.ceil(max / step) }, (_, i) => i * step), max]
}

function MatchSolution({ matching, prompt }: { matching: Matching; prompt: number }) {
  return (
    <p className="flex flex-wrap items-center gap-3">
      <Label>{matching.prompts[prompt].label}</Label>
      <ItemContent item={matching.prompts[prompt]} imageClass="h-10" />
      <span aria-hidden>→</span>
      {matching.solutions?.[prompt].map((option) => (
        <span key={option} className="flex items-center">
          <Label>{matching.options[option].label}</Label>
          <ItemContent item={matching.options[option]} imageClass="h-8" />
        </span>
      ))}
    </p>
  )
}

interface GradingProps {
  view: ReceivedView
  questionIndex: number
  question: Question
  answers: Answer[]
  call: Call
}

function Grading({ view, questionIndex, question, answers, call }: GradingProps) {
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
          {question.grouping && <GroupingBoard grouping={question.grouping} />}
          {question.ordering?.solution?.map((i) => {
            const { label, text, name } = question.ordering!.items[i]
            return (
              <p key={i} className="flex items-center gap-2">
                <Label>{label}</Label>
                <strong>{text}</strong>
                <span className="text-brass">{name}</span>
              </p>
            )
          })}
          {question.note && <p className="text-brass">{question.note}</p>}
        </div>
        {question.media
          .filter((m) => m.type === 'image')
          .map((m) => (
            <img key={m.url} src={m.url} alt="" className="h-24 rounded-lg" />
          ))}
        {question.coloring && (
          <ColoringImage url={question.coloring} colors={question.fields.map((f) => f.solution)} className="h-28 w-40 rounded-lg p-2" />
        )}
      </div>
      {question.fields.map((field, i) => (
        <div key={i} className="space-y-2">
          {question.matching ? (
            <MatchSolution matching={question.matching} prompt={i} />
          ) : (
            <p>
              <span className="text-muted">
                {field.label}
                {field.solution && ': '}
              </span>
              <strong className="text-lg">{question.coloring ? <Swatch color={field.solution} /> : field.solution}</strong>
            </p>
          )}
          {answers.map((answer) => (
            <div key={answer.teamId} className="bg-bar flex flex-wrap items-center gap-x-4 gap-y-2 rounded-lg p-2 pl-3">
              <span className="text-muted w-32 truncate">{view.teams.find((t) => t.id === answer.teamId)?.name}</span>
              <span className="min-w-32 flex-1 font-semibold break-words">
                {(question.coloring ? answer.values[i] && <Swatch color={answer.values[i]} /> : formatSlot(question, i, answer.values[i])) || <span className="text-muted font-normal">keine Antwort</span>}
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

function Teams({ teams, categoryId, showAnswered, call }: { teams: Team[]; categoryId?: string; showAnswered: boolean; call: Call }) {
  const [editing, setEditing] = useState(false)

  const rename = (team: Team) => {
    const name = prompt('Neuer Teamname', team.name)
    if (name) void call('RenameTeam', team.id, name)
  }
  const remove = (team: Team) => {
    if (confirm(`Team „${team.name}“ mit allen Antworten entfernen?`)) void call('RemoveTeam', team.id)
  }

  return (
    <section className="border-rail space-y-3 rounded-xl border-2 p-4">
      <div className="flex items-center justify-between">
        <h2 className="text-xl font-bold">Teams</h2>
        {teams.length > 0 && (
          <button className="text-brass font-semibold" onClick={() => setEditing(!editing)}>
            {editing ? 'Fertig' : 'Bearbeiten'}
          </button>
        )}
      </div>
      {teams.length === 0 && <p className="text-muted">Noch hat sich kein Team angemeldet.</p>}
      {teams.map((team) => (
        <div key={team.id} className="space-y-2">
          <div className="flex items-baseline gap-2">
            <span className="min-w-0 flex-1 font-semibold break-words">{team.name}</span>
            {categoryId && team.jokerCategoryId === categoryId && <JokerBadge />}
            {!team.connected && <span className="text-wrong text-sm">offline</span>}
            {showAnswered && team.hasAnswered && <span className="text-correct text-sm">hat geantwortet</span>}
            <span className="font-display text-xl">{formatPoints(team.total)}</span>
          </div>
          {editing && (
            <div className="flex flex-wrap gap-1 text-sm">
              <button className="btn" onClick={() => call('Adjust', team.id, -0.5)}>
                −0,5
              </button>
              <button className="btn" onClick={() => call('Adjust', team.id, 0.5)}>
                +0,5
              </button>
              <button className="btn" onClick={() => rename(team)}>
                Umbenennen
              </button>
              <button className="btn" onClick={() => remove(team)}>
                Entfernen
              </button>
            </div>
          )}
        </div>
      ))}
    </section>
  )
}

const SOUND_LABELS: [Sound, string][] = [
  ['intro', 'Intro'],
  ['think1', 'Denken 1'],
  ['think2', 'Denken 2'],
  ['inputClosed', 'Lock In 1'],
  ['grading', 'Lock In 2'],
  ['winner', 'Sieger'],
]

function Soundboard({ playing, call }: { playing: Sound | null; call: Call }) {
  return (
    <section className="border-rail space-y-3 rounded-xl border-2 p-4">
      <h2 className="text-xl font-bold">Soundboard</h2>
      <div className="grid grid-cols-2 gap-2">
        {SOUND_LABELS.map(([sound, label]) => (
          <button key={sound} className="btn px-2" onClick={() => call('PlaySound', sound)}>
            {label}
          </button>
        ))}
      </div>
      <button className="btn w-full" disabled={!playing} onClick={() => call('StopSound')}>
        Ton stoppen
      </button>
    </section>
  )
}

function Jump({ view, call }: { view: ReceivedView; call: Call }) {
  return (
    <section className="border-rail space-y-2 rounded-xl border-2 p-4">
      <h2 className="text-xl font-bold">Zu Kategorie springen</h2>
      {view.categories.slice(0, view.plannedCount).map((c, i) => (
        <button
          key={c.id}
          className={`btn w-full text-left ${i === view.categoryIndex ? 'border-brass' : ''}`}
          onClick={() => confirm(`Zu „${c.title}“ springen?`) && call('JumpToCategory', i)}
        >
          {i + 1}. {c.title}
        </button>
      ))}
    </section>
  )
}
