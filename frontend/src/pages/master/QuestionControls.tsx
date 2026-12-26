import type { ReactNode } from 'react'
import { Countdown } from '../../components/Countdown'
import { ItemContent } from '../../components/Item'
import type { Call } from '../../lib/hub'
import { revealMedia } from '../../lib/media'
import type { MediaTarget, Question } from '../../lib/types'
import { useAction } from '../../lib/useAction'
import type { ReceivedView } from '../../lib/useQuiz'

export function TimerControls({ view, call }: { view: ReceivedView; call: Call }) {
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

export function HintControls({ question, call }: { question: Question; call: Call }) {
  const { run, busy } = useAction()
  if (!question.hints) return null
  const { items, shown, total, auto } = question.hints
  return (
    <div className="flex flex-wrap items-center gap-3">
      <button className="btn" disabled={busy || shown >= total} onClick={() => run(() => call('ShowNextHint'))}>
        Nächsten Hinweis aufdecken
      </button>
      <span className="flex items-center gap-2">
        Hinweis {shown} von {total}: <ItemContent item={items[shown - 1]} imageClass="h-14" />
      </span>
      {auto && shown < total && <span className="text-muted">Kommt sonst von selbst, wenn der Timer abläuft.</span>}
    </div>
  )
}

export function MediaControls({ question, isReveal, call }: { question: Question; isReveal: boolean; call: Call }) {
  const video = isReveal ? question.solutionVideo : null
  const media = isReveal ? revealMedia(question) : question.media
  return (
    <>
      {media.some((m) => m.type !== 'image') && (
        <MediaButtons label={video ? 'Sound auf der Leinwand:' : 'Auf der Leinwand:'} target="files" call={call} />
      )}
      {video && (
        <MediaButtons label="YouTube auf der Leinwand:" target="youTube" call={call}>
          <a className="text-brass font-semibold underline" href={video.url} target="_blank" rel="noreferrer">
            In neuem Tab öffnen
          </a>
        </MediaButtons>
      )}
    </>
  )
}

function MediaButtons({ label, target, call, children }: { label: string; target: MediaTarget; call: Call; children?: ReactNode }) {
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="font-semibold">{label}</span>
      <button className="btn" onClick={() => call('ControlMedia', 'play', target)}>
        Abspielen
      </button>
      <button className="btn" onClick={() => call('ControlMedia', 'pause', target)}>
        Pause
      </button>
      <button className="btn" onClick={() => call('ControlMedia', 'restart', target)}>
        Von vorn
      </button>
      {children}
    </div>
  )
}
