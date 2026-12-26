import { QRCodeSVG } from 'qrcode.react'
import { useEffect, useRef, useState } from 'react'
import { GroupingBoard, HintsBoard, MatchingBoard, OrderingBoard } from '../components/Boards'
import { Cloze } from '../components/Cloze'
import { ColoringImage } from '../components/Coloring'
import { Countdown } from '../components/Countdown'
import { ErrorBoundary } from '../components/ErrorBoundary'
import { JokerBadge, Standings } from '../components/Standings'
import { SoundPlayer } from '../components/SoundPlayer'
import { Loading, Offline } from '../components/Status'
import { YouTubePlayer } from '../components/YouTubePlayer'
import { formatSlot, itemsInOrder, parseIndexes } from '../lib/answers'
import { formatPoints, pickOptions, roundLabel } from '../lib/format'
import { revealMedia } from '../lib/media'
import { rankTeams } from '../lib/ranking'
import type { Answer, Media, MediaCommand, Question } from '../lib/types'
import { useQuizCode } from '../lib/useQuizCode'
import { useQuiz, type ReceivedView } from '../lib/useQuiz'
import { useWakeLock } from '../lib/useWakeLock'

export function ScreenPage() {
  const { view, gone, connected } = useQuiz(useQuizCode(), 'screen')
  const [started, setStarted] = useState(false)
  useWakeLock()
  if (gone || !view) return <Loading gone={gone} />

  if (!started) {
    const start = () => {
      setStarted(true)
      // Not available everywhere (e.g. iPhone); the screen works in a normal window too.
      document.documentElement.requestFullscreen?.().catch(() => {})
    }
    return (
      <main className="grid min-h-dvh place-content-center gap-4 p-6 text-center">
        <button className="btn-primary text-3xl" onClick={start} autoFocus>
          Leinwand starten
        </button>
        <p className="text-muted">Der Klick schaltet Vollbild ein und erlaubt dem Browser, Ton abzuspielen.</p>
      </main>
    )
  }

  return (
    <main className="flex h-dvh flex-col gap-8 overflow-hidden px-16 py-10">
      <Offline connected={connected} />
      <SoundPlayer command={view.soundCommand} />
      <ErrorBoundary key={view.step}>
        <ScreenContent view={view} />
      </ErrorBoundary>
    </main>
  )
}

function ScreenContent({ view }: { view: ReceivedView }) {
  switch (view.phase) {
    case 'lobby':
      return <Lobby view={view} />
    case 'rules':
      return (
        <section className="flex flex-1 flex-col justify-center gap-8">
          <p className="text-muted text-3xl font-semibold">
            {roundLabel(view)}
            {view.teamsPick && view.categoryIndex === 0 && ' · Das Los hat entschieden'}
          </p>
          <h1 className="font-display text-brass text-8xl">{view.category!.title}</h1>
          {view.category!.subtitle && <p className="text-5xl font-bold">{view.category!.subtitle}</p>}
          <ul className="mt-4 list-disc space-y-4 pl-10 text-4xl">
            {view.category!.rules.map((rule) => (
              <li key={rule}>{rule}</li>
            ))}
          </ul>
          <Jokers view={view} />
        </section>
      )
    case 'picking':
      return <Picking view={view} />
    case 'question':
      return <QuestionScreen key={view.step} view={view} />
    case 'grading':
      return (
        <section className="flex flex-1 flex-col items-center justify-center gap-6 text-center">
          <h1 className="font-display text-brass text-8xl">Stifte weg!</h1>
          <p className="text-4xl">Die Antworten werden ausgewertet.</p>
        </section>
      )
    case 'reveal':
      return <RevealScreen key={view.step} view={view} />
    case 'standings':
      return (
        <section className="mx-auto flex w-full max-w-5xl flex-1 flex-col justify-center gap-8">
          <h1 className="font-display text-brass text-6xl">Zwischenstand</h1>
          <Standings teams={view.teams} categoryId={view.category!.id} />
        </section>
      )
    case 'final': {
      const winners = rankTeams(view.teams).filter((t) => t.rank === 1)
      return (
        <section className="mx-auto flex w-full max-w-5xl flex-1 flex-col justify-center gap-8">
          <p className="text-4xl font-bold">{winners.length > 1 ? 'Unentschieden! Es gewinnen' : 'Es gewinnt'}</p>
          <h1 className="font-display text-brass text-8xl break-words">{winners.map((t) => t.name).join(' und ')}</h1>
          <Standings teams={view.teams} />
        </section>
      )
    }
  }
}

/** Who doubles this category, and a reminder for those who still can. */
function Jokers({ view }: { view: ReceivedView }) {
  const doubling = view.teams.filter((t) => t.jokerCategoryId === view.category!.id)
  return (
    <div className="min-h-32 space-y-4 text-3xl">
      {view.teams.some((t) => t.jokerAvailable && !doubling.includes(t)) && (
        <p className="text-brass font-semibold">Joker noch da? Setzt ihn jetzt auf dem Handy, dann zählt diese Kategorie für euch doppelt.</p>
      )}
      {doubling.length > 0 && (
        <ul className="flex flex-wrap gap-4">
          {doubling.map((team) => (
            <li key={team.id} className="border-brass bg-bar flex items-center gap-4 rounded-xl border-2 px-5 py-2 font-bold">
              {team.name} <JokerBadge />
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

function Lobby({ view }: { view: ReceivedView }) {
  const url = `${location.origin}/${view.code}/team`
  return (
    <section className="grid flex-1 grid-cols-[1fr_auto] items-center gap-16">
      <div className="space-y-8">
        <h1 className="font-display text-brass text-9xl">Pubquiz</h1>
        {view.teams.length === 0 ? (
          <p className="text-4xl">Scannt den Code und meldet euer Team an.</p>
        ) : (
          <ul className="flex flex-wrap gap-4">
            {view.teams.map((team) => (
              <li key={team.id} className="border-brass bg-bar rounded-xl border-2 px-6 py-3 text-4xl font-bold">
                {team.name}
              </li>
            ))}
          </ul>
        )}
      </div>
      <div className="space-y-4 text-center">
        <div className="bg-cream rounded-2xl p-6">
          <QRCodeSVG value={url} size={360} bgColor="#f5ecd7" fgColor="#0f2a22" title="QR-Code zur Anmeldung" />
        </div>
        <p className="text-2xl font-semibold">{url.replace(/^https?:\/\//, '')}</p>
      </div>
    </section>
  )
}

function Picking({ view }: { view: ReceivedView }) {
  const options = pickOptions(view)
  const picker = view.teams.find((t) => t.id === view.pickerId)
  const isTie = picker && view.teams.filter((t) => t.total === picker.total).length > 1
  return (
    <section className="flex min-h-0 flex-1 flex-col justify-center gap-10">
      <div className="space-y-4">
        <p className="text-muted text-3xl font-semibold">
          {roundLabel(view)}
          {picker && (isTie ? ' · Das Los hat entschieden' : ' · Der letzte Platz darf wählen')}
        </p>
        <h1 className="font-display text-brass text-6xl break-words">
          {picker ? `${picker.name} wählt die nächste Kategorie` : 'Welche Kategorie kommt als Nächstes?'}
        </h1>
      </div>
      <ul className="grid grid-cols-2 gap-8">
        {options.map((category) => (
          <li key={category.id} className="border-rail bg-bar space-y-3 rounded-2xl border-2 px-10 py-14">
            <p className="text-5xl font-bold">{category.title}</p>
            {category.subtitle && <p className="text-muted text-3xl">{category.subtitle}</p>}
          </li>
        ))}
      </ul>
    </section>
  )
}

function Heading({ view, prefix }: { view: ReceivedView; prefix: string }) {
  return (
    <header className="flex items-baseline justify-between gap-8">
      <h1 className="font-display text-brass text-5xl">{view.category!.title}</h1>
      <p className="text-muted text-3xl font-semibold">
        {prefix} {view.questionIndex + 1} von {view.category!.questionCount}
      </p>
    </header>
  )
}

function QuestionScreen({ view }: { view: ReceivedView }) {
  const question = view.question!
  const answered = view.teams.filter((t) => t.hasAnswered).length
  return (
    <>
      <Heading view={view} prefix="Frage" />
      <div className="flex min-h-0 flex-1 flex-col justify-center gap-8">
        {question.text && <p className="text-4xl font-bold">{question.text}</p>}
        {question.cloze && (
          <div className="mx-auto max-w-[140vh] text-[3.5vh]">
            <Cloze text={question.cloze} fields={question.fields} />
          </div>
        )}
        {question.hints && <HintsBoard hints={question.hints} />}
        {question.matching && <MatchingBoard matching={question.matching} />}
        {question.grouping && <GroupingBoard grouping={question.grouping} />}
        {question.ordering && <OrderingBoard ordering={question.ordering} />}
        {question.coloring && <ColoringImage url={question.coloring} className="mx-auto min-h-0 w-full max-w-[110vh] flex-1 rounded-2xl p-[4vh]" />}
        <MediaList media={question.media} command={view.mediaCommand} />
      </div>
      <footer className="space-y-4">
        <Countdown view={view} large />
        <p className="text-muted flex justify-between text-2xl font-semibold">
          <span>{view.inputOpen ? instruction(question) : 'Zeit abgelaufen!'}</span>
          <span>
            {answered} von {view.teams.length} Teams haben geantwortet
          </span>
        </p>
      </footer>
    </>
  )
}

function instruction(question: Question) {
  if (question.matching) return 'Ordnet zu!'
  if (question.grouping) {
    const { groupCount, titleLabel } = question.grouping
    return `Bildet ${groupCount} Gruppen und ${titleLabel ? `nennt jeweils: ${titleLabel}` : 'sagt, was sie verbindet'}!`
  }
  if (question.ordering) return 'Bringt alles in die richtige Reihenfolge!'
  if (question.coloring) return 'Malt das Bild auf dem Handy aus!'
  const labels = question.fields.map((f) => f.label).join(' · ')
  const { hints } = question
  return hints?.auto && hints.shown < hints.total ? `${labels} · Nach Ablauf der Zeit kommt der nächste Hinweis` : labels
}

/** Matching answers are short enough for one line; everything else gets a line per slot. */
function TeamAnswer({ question, answer }: { question: Question; answer: Answer }) {
  const color = (slot: number) => (answer.points[slot] > 0 ? 'text-correct' : 'text-wrong')
  if (question.coloring)
    return (
      <div className="flex items-center gap-5">
        <ColoringImage url={question.coloring} colors={answer.values} className="h-[17vh] w-1/2 rounded-lg p-[1vh]" />
        <ul className="flex-1 text-xl">
          {question.fields.map((field, i) => (
            <li key={i} className="flex justify-between gap-3">
              <span>{field.label}</span>
              <span className={`font-bold ${color(i)}`}>+{formatPoints(answer.points[i])}</span>
            </li>
          ))}
        </ul>
      </div>
    )
  if (question.matching)
    return (
      <p className="flex flex-wrap items-baseline gap-x-6 text-2xl font-bold">
        {answer.values.map((value, i) => (
          <span key={i} className={color(i)}>
            {i + 1}: {formatSlot(question, i, value) || '–'}
          </span>
        ))}
        <span className="ml-auto">+{formatPoints(answer.points.reduce((sum, p) => sum + p, 0))}</span>
      </p>
    )
  if (question.ordering) {
    const { items, solution } = question.ordering
    const chosen = parseIndexes(answer.values[0])
    const kept = itemsInOrder(chosen, solution ?? [])
    return (
      <p className="flex items-baseline gap-5 text-3xl font-bold">
        {chosen.length === 0 && 'keine Antwort'}
        {chosen.map((i) => (
          <span key={i} className={kept.includes(i) ? 'text-correct' : 'text-wrong'}>
            {items[i].label}
          </span>
        ))}
        <span className="ml-auto text-2xl">+{formatPoints(answer.points[0])}</span>
      </p>
    )
  }
  return answer.values.map((value, i) => (
    <p key={i} className={`flex justify-between gap-4 ${question.grouping ? 'text-xl' : 'text-2xl'}`}>
      <span className="min-w-0 break-words">{formatSlot(question, i, value) || 'keine Antwort'}</span>
      <span className={`font-bold ${color(i)}`}>+{formatPoints(answer.points[i])}</span>
    </p>
  ))
}

function RevealScreen({ view }: { view: ReceivedView }) {
  const question = view.question!
  const media = revealMedia(question)
  return (
    <>
      <Heading view={view} prefix="Auflösung" />
      <div className="flex min-h-0 flex-1 items-center gap-12">
        <div className="flex h-full min-w-0 flex-1 flex-col justify-center gap-8">
          {question.text && <p className="text-3xl font-bold">{question.text}</p>}
          {question.cloze && (
            <div className="text-[2.9vh]">
              <Cloze text={question.cloze} fields={question.fields} />
            </div>
          )}
          {question.matching && <MatchingBoard matching={question.matching} />}
          {question.grouping && <GroupingBoard grouping={question.grouping} />}
          {question.ordering && <OrderingBoard ordering={question.ordering} />}
          {question.hints && media.length === 0 && <HintsBoard hints={question.hints} compact />}
          {question.solutionVideo ? (
            <YouTubePlayer video={question.solutionVideo} command={view.mediaCommand} />
          ) : (
            <MediaList media={media} command={view.mediaCommand} compact />
          )}
          {question.coloring && (
            <ColoringImage url={question.coloring} colors={question.fields.map((f) => f.solution)} className="h-[55vh] rounded-2xl p-[4vh]" />
          )}
          {!question.cloze && !question.matching && !question.grouping && !question.ordering && !question.coloring && (
            <dl className="space-y-3">
              {question.fields.map((field, i) => (
                <div key={i}>
                  <dt className="text-muted text-2xl">{field.label}</dt>
                  <dd className="text-5xl font-bold">{field.solution}</dd>
                </div>
              ))}
            </dl>
          )}
          {question.solutionText && <p className="text-3xl">{question.solutionText}</p>}
        </div>
        <ul className={`shrink-0 space-y-4 ${question.matching ? 'w-1/3' : 'w-2/5'}`}>
          {view.answers.map((answer) => (
            <li key={answer.teamId} className="border-rail bg-bar rounded-xl border-2 p-4">
              <p className="text-brass text-2xl font-bold break-words">
                {view.teams.find((t) => t.id === answer.teamId)?.name}
              </p>
              <TeamAnswer question={question} answer={answer} />
            </li>
          ))}
        </ul>
      </div>
    </>
  )
}

/** Images plus audio and video, which the quizmaster plays remotely. */
function MediaList({ media, command, compact = false }: { media: Media[]; command: MediaCommand | null; compact?: boolean }) {
  const container = useRef<HTMLDivElement>(null)
  const [playing, setPlaying] = useState(false)
  // A command from before this page was opened must not start any sound.
  const handled = useRef(command?.nonce)

  useEffect(() => {
    if (!command || handled.current === command.nonce) return
    handled.current = command.nonce
    container.current?.querySelectorAll<HTMLMediaElement>('audio, video').forEach((element) => {
      if (command.action === 'pause') return element.pause()
      if (command.action === 'restart') element.currentTime = 0
      element.play().catch((e) => console.error('Playback failed', e))
    })
  }, [command])

  if (media.length === 0) return null
  const size = `min-w-0 rounded-xl object-contain ${compact ? 'max-h-[50vh]' : 'max-h-full'}`
  const events = { onPlay: () => setPlaying(true), onPause: () => setPlaying(false), onEnded: () => setPlaying(false) }
  return (
    <div ref={container} className={`flex items-center gap-6 ${compact ? '' : 'min-h-0 flex-1 justify-center'}`}>
      {media.map((item) => {
        if (item.type === 'image')
          return <img key={item.url} src={item.url} alt="" className={size} />
        if (item.type === 'video')
          return <video key={item.url} src={item.url} preload="auto" className={size} {...events} />
        return (
          <div key={item.url} className="text-center">
            <audio src={item.url} preload="auto" {...events} />
            <p className={`text-9xl ${playing ? 'motion-safe:animate-pulse' : 'opacity-40'}`} aria-hidden>
              🔊
            </p>
          </div>
        )
      })}
    </div>
  )
}
