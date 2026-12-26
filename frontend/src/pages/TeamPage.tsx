import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { GroupingInput, MatchingInput, OrderingInput } from '../components/AnswerInputs'
import { ItemContent } from '../components/Boards'
import { Cloze } from '../components/Cloze'
import { ColoringInput, Swatch } from '../components/Coloring'
import { Countdown } from '../components/Countdown'
import { ErrorBoundary } from '../components/ErrorBoundary'
import { OrderingResult, Review } from '../components/Review'
import { JokerBadge } from '../components/Standings'
import { ErrorMessage, Loading, Offline } from '../components/Status'
import { formatPoints, pickOptions, pointsLabel } from '../lib/format'
import { formatSlot, parseIndexes } from '../lib/answers'
import { rankTeams } from '../lib/ranking'
import { useQuizCode } from '../lib/useQuizCode'
import { useQuiz, type ReceivedView } from '../lib/useQuiz'
import { useWakeLock } from '../lib/useWakeLock'

export function TeamPage() {
  const code = useQuizCode()
  const storageKey = `pubquiz.team.${code}`
  const [teamId, setTeamId] = useState(() => localStorage.getItem(storageKey))

  const enter = (id: string) => {
    localStorage.setItem(storageKey, id)
    setTeamId(id)
  }
  const leave = useCallback(() => {
    localStorage.removeItem(storageKey)
    setTeamId(null)
  }, [storageKey])

  return teamId ? <Play code={code} teamId={teamId} onGone={leave} /> : <Join code={code} onJoined={enter} />
}

function Join({ code, onJoined }: { code: string; onJoined: (teamId: string) => void }) {
  const { view, gone, connected, error, clearError, call } = useQuiz(code, 'screen')
  const [name, setName] = useState('')
  if (gone || !view) return <Loading gone={gone} />

  const join = async (event: FormEvent) => {
    event.preventDefault()
    const id = await call<string>('Join', name)
    if (id) onJoined(id)
  }

  return (
    <main className="mx-auto max-w-md space-y-8 p-6 pt-12">
      <Offline connected={connected} />
      <ErrorMessage error={error} onClose={clearError} />
      <form onSubmit={join} className="space-y-4">
        <h1 className="font-display text-brass text-4xl">Kapitän werden</h1>
        <label className="block space-y-2">
          <span className="font-semibold">Wie heißt euer Team?</span>
          <input className="field" value={name} maxLength={30} required onChange={(e) => setName(e.target.value)} />
        </label>
        <button className="btn-primary w-full" disabled={!name.trim() || !connected}>
          Team anmelden
        </button>
      </form>

      {view.teams.length > 0 && (
        <section className="space-y-3">
          <h2 className="font-semibold">Oder ein bestehendes Team übernehmen</h2>
          {view.teams.map((team) => (
            <button key={team.id} className="btn w-full text-left" onClick={() => onJoined(team.id)}>
              {team.name}
            </button>
          ))}
        </section>
      )}
    </main>
  )
}

function Play({ code, teamId, onGone }: { code: string; teamId: string; onGone: () => void }) {
  const { view, gone, connected, callOrThrow } = useQuiz(code, 'team', teamId, onGone)
  useWakeLock()
  const team = view?.teams.find((t) => t.id === teamId)
  if (gone || !view || !team) return <Loading gone={gone} />

  return (
    <main className="mx-auto flex min-h-dvh max-w-md flex-col gap-6 p-5">
      <Offline connected={connected} />
      <header className="border-rail flex items-baseline justify-between gap-4 border-b-2 pb-3">
        <span className="min-w-0 text-lg font-bold break-words">{team.name}</span>
        {view.category && (
          <span className="text-muted text-right">
            {view.category.title} {team.jokerCategoryId === view.category.id && <JokerBadge />}
          </span>
        )}
      </header>
      <ErrorBoundary key={view.step}>
        <TeamContent view={view} teamId={teamId} connected={connected} callOrThrow={callOrThrow} />
      </ErrorBoundary>
    </main>
  )
}

type SubmitCall = (method: string, ...args: unknown[]) => Promise<unknown>

function TeamContent(props: { view: ReceivedView; teamId: string; connected: boolean; callOrThrow: SubmitCall }) {
  const { view, teamId } = props
  switch (view.phase) {
    case 'lobby':
      return <Message title="Ihr seid dabei!" text="Gleich geht es los. Schaut auf die Leinwand." />
    case 'rules':
      return (
        <section className="space-y-4">
          <h1 className="font-display text-brass text-4xl">{view.category!.title}</h1>
          <ul className="list-disc space-y-2 pl-5 text-lg">
            {view.category!.rules.map((rule) => (
              <li key={rule}>{rule}</li>
            ))}
          </ul>
          <Joker {...props} />
        </section>
      )
    case 'picking':
      return <Pick {...props} />
    case 'question':
      return <AnswerForm key={`${view.category!.id}/${view.questionIndex}`} {...props} />
    case 'grading':
      return <Message title="Stifte weg!" text="Eure Antworten werden gerade ausgewertet." />
    case 'reveal':
      return <OwnResult view={view} teamId={teamId} />
    case 'standings':
    case 'final': {
      const ranked = rankTeams(view.teams)
      const own = ranked.find((t) => t.id === teamId)!
      const title = view.phase === 'final' && own.rank === 1 ? 'Gewonnen!' : `Platz ${own.rank}`
      const text = `Ihr habt ${pointsLabel(own.total)}.${view.phase === 'standings' ? ` Diese Kategorie: +${formatPoints(own.categoryPoints)}` : ''}`
      if (!view.review?.categories.length) return <Message title={title} text={text} />
      return (
        <>
          <section className="space-y-3 py-6 text-center">
            <h1 className="font-display text-brass text-4xl">{title}</h1>
            <p className="text-xl">{text}</p>
          </section>
          <Review {...view.review} jokerCategoryId={own.jokerCategoryId} />
        </>
      )
    }
  }
}

/** Once per quiz, a team may let a category count twice. */
function Joker({ view, teamId, connected, callOrThrow }: Parameters<typeof TeamContent>[0]) {
  const [state, setState] = useState<'idle' | 'busy' | 'failed'>('idle')
  const team = view.teams.find((t) => t.id === teamId)!
  const category = view.category!
  const isSet = team.jokerCategoryId === category.id
  const set = async (enabled: boolean) => {
    setState('busy')
    await callOrThrow('SetJoker', teamId, category.id, enabled).then(
      () => setState('idle'),
      () => setState('failed'),
    )
  }

  if (!team.jokerAvailable)
    return (
      <p className="text-muted">
        {isSet
          ? 'Euer Joker gilt: Diese Kategorie zählt für euch doppelt.'
          : `Euren Joker habt ihr schon eingesetzt: ${view.categories.find((c) => c.id === team.jokerCategoryId)?.title}.`}
      </p>
    )
  return (
    <div className={`bg-bar space-y-3 rounded-xl border-2 p-4 ${isSet ? 'border-brass' : 'border-rail'}`}>
      <h2 className="text-xl font-bold">{isSet ? 'Joker gesetzt' : 'Euer Joker'}</h2>
      <p>
        {isSet
          ? 'Diese Kategorie zählt für euch doppelt. Bis zur ersten Frage könnt ihr es euch noch anders überlegen.'
          : 'Einmal im Quiz zählt eine Kategorie für euch doppelt. Setzen könnt ihr ihn nur vor der ersten Frage.'}
      </p>
      {state === 'failed' && <p className="text-wrong font-semibold">Das hat nicht geklappt. Versucht es noch einmal.</p>}
      <button className={`w-full ${isSet ? 'btn' : 'btn-primary'}`} disabled={!connected || state === 'busy'} onClick={() => set(!isSet)}>
        {isSet ? 'Joker zurücknehmen' : 'Diese Kategorie doppelt zählen'}
      </button>
    </div>
  )
}

function Pick({ view, teamId, connected, callOrThrow }: Parameters<typeof TeamContent>[0]) {
  const [state, setState] = useState<'idle' | 'busy' | 'failed'>('idle')
  if (view.pickerId !== teamId) {
    const picker = view.teams.find((t) => t.id === view.pickerId)
    return <Message title="Gleich geht es weiter" text={`${picker?.name ?? 'Der Quizmaster'} wählt die nächste Kategorie.`} />
  }
  const pick = async (categoryId: string) => {
    setState('busy')
    // On success the next view replaces this page.
    await callOrThrow('PickCategory', view.step, categoryId).then(
      () => setState('idle'),
      () => setState('failed'),
    )
  }
  return (
    <section className="space-y-4">
      <h1 className="font-display text-brass text-4xl">Ihr dürft wählen!</h1>
      <p className="text-lg">Welche Kategorie kommt als Nächstes?</p>
      {state === 'failed' && <p className="text-wrong font-semibold">Das hat nicht geklappt. Versucht es noch einmal.</p>}
      {pickOptions(view).map((category) => (
        <button
          key={category.id}
          className="btn w-full py-3 text-left"
          disabled={!connected || state === 'busy'}
          onClick={() => pick(category.id)}
        >
          <span className="block text-lg">{category.title}</span>
          {category.subtitle && <span className="text-muted block font-normal">{category.subtitle}</span>}
        </button>
      ))}
    </section>
  )
}

function Message({ title, text }: { title: string; text: string }) {
  return (
    <section className="flex flex-1 flex-col justify-center gap-3 pb-24 text-center">
      <h1 className="font-display text-brass text-4xl">{title}</h1>
      <p className="text-xl">{text}</p>
    </section>
  )
}

const SAVE_DELAY_MS = 300

/** Saves while typing, so the last state counts when the time is up. */
function AnswerForm({ view, teamId, connected, callOrThrow }: {
  view: ReceivedView
  teamId: string
  connected: boolean
  callOrThrow: SubmitCall
}) {
  const question = view.question!
  const { id: categoryId } = view.category!
  const { questionIndex, inputOpen } = view
  const [values, setValues] = useState(
    () => view.answers.find((a) => a.teamId === teamId)?.values ?? question.fields.map(() => ''),
  )
  const [status, setStatus] = useState<'idle' | 'saving' | 'saved' | 'failed'>('idle')
  const unsaved = useRef<string[] | null>(null)

  const save = useCallback(async () => {
    const pending = unsaved.current
    if (!pending) return
    unsaved.current = null
    try {
      await callOrThrow('Submit', teamId, categoryId, questionIndex, pending)
      if (!unsaved.current) setStatus('saved')
    } catch {
      unsaved.current ??= pending
      setStatus('failed')
    }
  }, [callOrThrow, teamId, categoryId, questionIndex])

  useEffect(() => {
    if (!unsaved.current || !connected) return
    // Once the input closes there is only a short grace period, so do not wait any longer.
    const timeout = setTimeout(() => void save(), inputOpen ? SAVE_DELAY_MS : 0)
    return () => clearTimeout(timeout)
  }, [values, inputOpen, connected, save])

  // The quizmaster may move on while the last keystrokes are still waiting.
  useEffect(() => () => void save(), [save])

  const change = (next: string[]) => {
    unsaved.current = next
    setValues(next)
    setStatus('saving')
  }

  return (
    <section className="space-y-5">
      <div className="space-y-2">
        <h1 className="font-display text-brass text-3xl">Frage {questionIndex + 1}</h1>
        {question.text && <p className="text-lg">{question.text}</p>}
      </div>
      {question.hints && (
        <div className="border-rail space-y-2 border-l-4 pl-4">
          <ul className={question.hints.items.some((hint) => hint.images.length) ? 'flex flex-wrap gap-2' : 'space-y-1 text-lg'}>
            {question.hints.items.map((hint) => (
              <li key={hint.label}>
                <ItemContent item={hint} imageClass="h-24" />
              </li>
            ))}
          </ul>
          <p className="text-brass font-semibold">Eine Antwort oder Änderung bringt jetzt höchstens {pointsLabel(question.hints.worth)}.</p>
        </div>
      )}
      <Countdown view={view} />
      {question.matching && (
        <MatchingInput matching={question.matching} values={values} disabled={!inputOpen} onChange={change} />
      )}
      {question.grouping && (
        <GroupingInput grouping={question.grouping} values={values} disabled={!inputOpen} onChange={change} />
      )}
      {question.ordering && (
        <OrderingInput ordering={question.ordering} values={values} disabled={!inputOpen} onChange={change} />
      )}
      {question.coloring && (
        <ColoringInput url={question.coloring} fields={question.fields} values={values} disabled={!inputOpen} onChange={change} />
      )}
      {!question.matching && !question.grouping && !question.ordering && !question.coloring && question.fields.map((field, i) => (
        <label key={i} className="block space-y-2">
          <span className="font-semibold">{field.label}</span>
          <input
            className="field"
            value={values[i]}
            maxLength={300}
            inputMode={field.isNumber ? 'numeric' : undefined}
            disabled={!inputOpen}
            autoComplete="off"
            autoCorrect="off"
            onChange={(e) => change(values.with(i, e.target.value))}
          />
        </label>
      ))}
      <p role="status" className={`font-semibold ${status === 'failed' ? 'text-wrong' : 'text-muted'}`}>
        {!inputOpen
          ? status === 'failed'
            ? 'Zeit abgelaufen. Eure letzte Änderung kam nicht mehr an.'
            : 'Zeit abgelaufen, eure Antwort ist abgegeben.'
          : { idle: 'Eure Antwort wird automatisch gespeichert.', saving: 'Speichert …', saved: 'Gespeichert ✓', failed: 'Noch nicht gespeichert.' }[status]}
      </p>
      {question.cloze && (
        <div className="text-lg">
          <Cloze text={question.cloze} fields={question.fields} />
        </div>
      )}
    </section>
  )
}

function OwnResult({ view, teamId }: { view: ReceivedView; teamId: string }) {
  const answer = view.answers.find((a) => a.teamId === teamId)
  const question = view.question!
  const { matching } = question
  // The phone does not show the options during the reveal, so letters alone would say little.
  const optionNames = (indexes: number[]) => indexes.map((o) => matching!.options[o].text ?? matching!.options[o].label).join(' + ')
  const given = (slot: number) => {
    const value = answer?.values[slot] ?? ''
    return matching ? optionNames(parseIndexes(value)) : formatSlot(question, slot, value)
  }
  const solution = (slot: number) =>
    matching?.solutions
      ? [matching.prompts[slot].name, optionNames(matching.solutions[slot])].filter(Boolean).join(': ')
      : question.fields[slot].solution
  return (
    <section className="space-y-5">
      <h1 className="font-display text-brass text-3xl">Auflösung {view.questionIndex + 1}</h1>
      {question.ordering && (
        <>
          <p className="text-xl font-bold">+{pointsLabel(answer?.points[0] ?? 0)}</p>
          <OrderingResult ordering={question.ordering} value={answer?.values[0] ?? ''} />
        </>
      )}
      {!question.ordering && question.fields.map((field, i) => (
        <div key={i} className="border-rail bg-bar space-y-1 rounded-xl border-2 p-4">
          <p className="text-muted">{field.label}</p>
          {solution(i) && <p className="text-xl font-bold">{question.coloring ? <Swatch color={solution(i)} /> : solution(i)}</p>}
          <p className="flex justify-between gap-4">
            <span className="min-w-0 break-words">Eure Antwort: {question.coloring ? <Swatch color={answer?.values[i]} /> : given(i) || 'keine'}</span>
            <span className={`shrink-0 font-bold ${answer?.points[i] ? 'text-correct' : 'text-wrong'}`}>
              +{formatPoints(answer?.points[i] ?? 0)}
            </span>
          </p>
        </div>
      ))}
    </section>
  )
}
