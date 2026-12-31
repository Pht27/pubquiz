import { Link } from 'react-router-dom'
import { ErrorBoundary } from '../components/ErrorBoundary'
import { Rules } from '../components/Rules'
import { ErrorMessage, Loading, Offline } from '../components/Status'
import { roundLabel } from '../lib/format'
import type { Call } from '../lib/hub'
import { useQuizCode } from '../lib/useQuizCode'
import { useQuiz, type ReceivedView } from '../lib/useQuiz'
import { CategoryPicker } from './master/CategoryPicker'
import { FirstCategory } from './master/FirstCategory'
import { Grading } from './master/Grading'
import { Jump } from './master/Jump'
import { HintControls, MediaControls, TimerControls } from './master/QuestionControls'
import { Rounds } from './master/Rounds'
import { Soundboard } from './master/Soundboard'
import { StandingsSwitch } from './master/StandingsSwitch'
import { Teams } from './master/Teams'
import { Templates } from './master/Templates'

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
          <StandingsSwitch view={view} call={call} />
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
      if (view.categoryIndex + 1 === view.plannedCount && view.plannedCount < view.roundCount) return 'Weiter: Kategorien auslosen'
      return view.categoryIndex + 1 < view.plannedCount
        ? `Weiter: ${view.categories[view.categoryIndex + 1].title}`
        : 'Weiter: Siegerehrung'
    case 'picking':
      return 'Kategorie wird gewählt …'
    case 'final':
      return 'Quiz beendet'
  }
}

function FinishButton({ call }: { call: Call }) {
  return (
    <button className="btn" onClick={() => confirm('Keine weitere Kategorie spielen?') && call('Finish')}>
      Zur Siegerehrung
    </button>
  )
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
            Das letzte Team wählt die nächste Kategorie
          </label>
          <FirstCategory view={view} call={call} />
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
          {view.plannedCount > 0 && <FinishButton call={call} />}
        </>
      )
    }
    case 'rules':
      return (
        <>
          {heading('Regeln')}
          <Rules rules={category!.rules} className="space-y-1 pl-5 text-lg" />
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
          <CategoryPicker view={view} call={call} />
          {view.categoryIndex + 1 < view.roundCount && <FinishButton call={call} />}
        </>
      )
    case 'final':
      return (
        <>
          {heading('Siegerehrung')}
          <a className="btn inline-block" href={`/${view.code}/ergebnis`} target="_blank" rel="noreferrer">
            Zusammenfassung und Urkunden
          </a>
        </>
      )
  }
}
