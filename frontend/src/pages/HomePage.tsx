import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { createQuiz, listQuizzes } from '../lib/api'
import type { QuizSummary } from '../lib/types'

const REFRESH_MS = 5000

export function HomePage() {
  const navigate = useNavigate()
  const [quizzes, setQuizzes] = useState<QuizSummary[] | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    const refresh = () =>
      listQuizzes().then(
        (list) => {
          setQuizzes(list)
          setError(null)
        },
        () => setError('Der Server ist gerade nicht erreichbar.'),
      )
    void refresh()
    const interval = setInterval(refresh, REFRESH_MS)
    return () => clearInterval(interval)
  }, [])

  const create = async () => {
    try {
      const { code } = await createQuiz()
      void navigate(`/${code}/quizmaster`)
    } catch {
      setError('Das Quiz konnte nicht angelegt werden.')
    }
  }

  return (
    <main className="mx-auto min-h-dvh max-w-md space-y-8 p-6 pt-16">
      <h1 className="font-display text-brass text-6xl">Pubquiz</h1>
      {error && (
        <p role="alert" className="text-wrong font-semibold">
          {error}
        </p>
      )}
      {quizzes && quizzes.length > 0 && (
        <section className="space-y-3">
          <h2 className="text-xl font-bold">Bei einem Quiz mitmachen</h2>
          {quizzes.map((quiz) => (
            <Link key={quiz.code} to={`/${quiz.code}`} className="btn flex items-baseline gap-4 py-3">
              <span className="font-display text-brass text-2xl">{quiz.code}</span>
              <span className="min-w-0 flex-1 break-words">{quiz.teams.join(', ') || 'Noch keine Teams'}</span>
              <span className="text-muted shrink-0 font-normal">{describe(quiz)}</span>
            </Link>
          ))}
        </section>
      )}
      <button className={quizzes?.length ? 'btn w-full py-3 text-lg' : 'btn-primary w-full text-xl'} onClick={create}>
        Neues Quiz anlegen
      </button>
    </main>
  )
}

function describe({ phase, createdAt }: QuizSummary) {
  const day = new Date(createdAt).toLocaleDateString('de-DE', { day: 'numeric', month: 'numeric' })
  return phase === 'lobby' ? `${day} offen` : phase === 'final' ? `${day} beendet` : `${day} läuft`
}
