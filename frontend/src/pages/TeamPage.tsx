import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { QuestionPages } from '../components/Cloze'
import { Countdown } from '../components/Countdown'
import { ErrorBoundary } from '../components/ErrorBoundary'
import { HintList } from '../components/Hints'
import { Review } from '../components/Review'
import { Rules } from '../components/Rules'
import { JokerBadge } from '../components/Standings'
import { ActionFailed, ErrorMessage, Loading, Offline } from '../components/Status'
import { formatPoints, pickOptions, pointsLabel } from '../lib/format'
import type { CallOrThrow } from '../lib/hub'
import { rankTeams } from '../lib/ranking'
import { useAction } from '../lib/useAction'
import { useQuizCode } from '../lib/useQuizCode'
import { useQuiz, type ReceivedView } from '../lib/useQuiz'
import { useWakeLock } from '../lib/useWakeLock'
import { typeOf } from '../questions'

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
    const id = await call('Join', name)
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

interface TeamProps {
  view: ReceivedView
  teamId: string
  connected: boolean
  callOrThrow: CallOrThrow
}

function TeamContent(props: TeamProps) {
  const { view, teamId } = props
  switch (view.phase) {
    case 'lobby':
      return <Message title="Ihr seid dabei!" text="Gleich geht es los. Schaut auf die Leinwand." />
    case 'rules':
      return (
        <section className="space-y-4">
          <h1 className="font-display text-brass text-4xl">{view.category!.title}</h1>
          <Rules rules={view.category!.rules} className="space-y-2 pl-5 text-lg" />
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
      return <Reveal view={view} teamId={teamId} />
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
            <Link className="btn inline-block" to={`/${view.code}/ergebnis?team=${teamId}`}>
              Urkunde und Zusammenfassung
            </Link>
          </section>
          <Review {...view.review} jokerCategoryId={own.jokerCategoryId} />
        </>
      )
    }
  }
}

/** Once per quiz, a team may let a category count twice. */
function Joker({ view, teamId, connected, callOrThrow }: TeamProps) {
  const { run, busy, failed } = useAction()
  const team = view.teams.find((t) => t.id === teamId)!
  const category = view.category!
  const isSet = team.jokerCategoryId === category.id
  const set = (enabled: boolean) => run(() => callOrThrow('SetJoker', teamId, category.id, enabled))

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
      {failed && <ActionFailed />}
      <button className={`w-full ${isSet ? 'btn' : 'btn-primary'}`} disabled={!connected || busy} onClick={() => set(!isSet)}>
        {isSet ? 'Joker zurücknehmen' : 'Diese Kategorie doppelt zählen'}
      </button>
    </div>
  )
}

function Pick({ view, teamId, connected, callOrThrow }: TeamProps) {
  const { run, busy, failed } = useAction()
  if (view.pickerId !== teamId) {
    const picker = view.teams.find((t) => t.id === view.pickerId)
    return <Message title="Gleich geht es weiter" text={`${picker?.name ?? 'Der Quizmaster'} wählt die nächste Kategorie.`} />
  }
  // On success the next view replaces this page.
  const pick = (categoryId: string) => run(() => callOrThrow('PickCategory', view.step, categoryId))

  return (
    <section className="space-y-4">
      <h1 className="font-display text-brass text-4xl">Ihr dürft wählen!</h1>
      <p className="text-lg">Welche Kategorie kommt als Nächstes?</p>
      {failed && <ActionFailed />}
      {pickOptions(view).map((category) => (
        <button
          key={category.id}
          className="btn w-full py-3 text-left"
          disabled={!connected || busy}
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
function AnswerForm({ view, teamId, connected, callOrThrow }: TeamProps) {
  const question = view.question!
  const { Input } = typeOf(question)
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
      {/* Sound only plays on the screen, or the phones in the room would talk over each other. */}
      {question.media.filter((m) => m.type === 'image').map(({ url }) => (
        <img key={url} src={url} alt="" className="mx-auto max-h-[45dvh] max-w-full rounded-lg object-contain" />
      ))}
      {question.hints && (
        <div className="border-rail space-y-2 border-l-4 pl-4">
          <HintList hints={question.hints} imageClass="h-24" textClass="space-y-1 text-lg" />
          <p className="text-brass font-semibold">Eine Antwort oder Änderung bringt jetzt höchstens {pointsLabel(question.hints.worth)}.</p>
        </div>
      )}
      <Countdown view={view} />
      <Input question={question} values={values} disabled={!inputOpen} onChange={change} />
      <p role="status" className={`font-semibold ${status === 'failed' ? 'text-wrong' : 'text-muted'}`}>
        {!inputOpen
          ? status === 'failed'
            ? 'Zeit abgelaufen. Eure letzte Änderung kam nicht mehr an.'
            : 'Zeit abgelaufen, eure Antwort ist abgegeben.'
          : { idle: 'Eure Antwort wird automatisch gespeichert.', saving: 'Speichert …', saved: 'Gespeichert ✓', failed: 'Noch nicht gespeichert.' }[status]}
      </p>
      {(question.cloze ?? question.passage) && (
        <div className="text-lg">
          <QuestionPages question={question} />
        </div>
      )}
    </section>
  )
}

function Reveal({ view, teamId }: { view: ReceivedView; teamId: string }) {
  const question = view.question!
  const { OwnResult } = typeOf(question)
  const answer = view.answers.find((a) => a.teamId === teamId)!
  return (
    <section className="space-y-5">
      <h1 className="font-display text-brass text-3xl">Auflösung {view.questionIndex + 1}</h1>
      <OwnResult question={question} answer={answer} />
    </section>
  )
}
