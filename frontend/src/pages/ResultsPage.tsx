import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Loading } from '../components/Status'
import { rankTeams } from '../lib/ranking'
import { useQuiz } from '../lib/useQuiz'
import { useQuizCode } from '../lib/useQuizCode'
import { Certificate } from './results/Certificate'
import { Summary } from './results/Summary'

const DEFAULT_OCCASION = 'Pubquiz'

/** Summary and certificates, to print or save as PDF. With `?team=`, starts with the certificate of that team. */
export function ResultsPage() {
  const code = useQuizCode()
  const { view, gone } = useQuiz(code, 'screen')
  const [params] = useSearchParams()
  const [shown, setShown] = useState(params.get('team') ?? 'summary')
  const [occasionInput, setOccasion] = useState(DEFAULT_OCCASION)

  const teams = rankTeams(view?.teams ?? [])
  const certified = shown === 'all' ? teams : teams.filter((t) => t.id === shown)
  // Browsers suggest it as the name of the PDF.
  const title = shown === 'all' ? 'Urkunden' : certified.length ? `Urkunde ${certified[0].name}` : 'Zusammenfassung'
  useEffect(() => {
    const before = document.title
    document.title = `${title} Pubquiz ${code}`
    return () => {
      document.title = before
    }
  }, [title, code])

  if (gone || !view) return <Loading gone={gone} />
  const { results } = view
  if (!results || teams.length === 0)
    return (
      <main className="grid min-h-dvh place-content-center gap-4 p-6 text-center text-xl">
        <p>{results ? 'Bei diesem Quiz war kein Team dabei.' : 'Zusammenfassung und Urkunden gibt es ab der Siegerehrung.'}</p>
        <Link to={`/${code}`} className="btn-primary">
          Zum Quiz
        </Link>
      </main>
    )

  const occasion = occasionInput.trim() || DEFAULT_OCCASION
  const date = new Date(results.playedAt).toLocaleDateString('de-DE', { day: 'numeric', month: 'long', year: 'numeric' })
  return (
    <main>
      <div className="mx-auto flex max-w-[210mm] flex-wrap items-end gap-4 p-4 print:hidden">
        <label className="min-w-48 flex-1 space-y-1">
          <span className="font-semibold">Anzeigen</span>
          <select className="field" value={certified.length ? shown : 'summary'} onChange={(e) => setShown(e.target.value)}>
            <option value="summary">Zusammenfassung</option>
            <option value="all">Alle Urkunden</option>
            {teams.map((team) => (
              <option key={team.id} value={team.id}>
                Urkunde: {team.name}
              </option>
            ))}
          </select>
        </label>
        <label className="min-w-48 flex-1 space-y-1">
          <span className="font-semibold">Anlass</span>
          <input
            className="field"
            value={occasionInput}
            maxLength={30}
            placeholder={DEFAULT_OCCASION}
            onChange={(e) => setOccasion(e.target.value)}
          />
        </label>
        <button className="btn-primary" onClick={() => window.print()}>
          Drucken oder als PDF sichern
        </button>
      </div>
      <div className="space-y-6 pb-6 print:space-y-0 print:pb-0">
        {certified.length === 0 && <Summary teams={teams} results={results} occasion={occasion} date={date} />}
        {certified.map((team) => (
          <Certificate
            key={team.id}
            team={team}
            isShared={teams.some((t) => t.id !== team.id && t.rank === team.rank)}
            results={results}
            occasion={occasion}
            date={date}
          />
        ))}
      </div>
    </main>
  )
}
