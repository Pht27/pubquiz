import { Link } from 'react-router-dom'
import { useQuizCode } from '../lib/useQuizCode'

export function QuizPage() {
  const code = useQuizCode()
  return (
    <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center gap-4 p-6">
      <h1 className="font-display text-brass mb-6 text-5xl">Quiz {code}</h1>
      <Link to={`/${code}/team`} className="btn-primary text-center text-xl">
        Kapitän werden
      </Link>
      <Link to={`/${code}/quizmaster`} className="btn py-3 text-center text-lg">
        Quizmaster werden
      </Link>
      <Link to={`/${code}/leinwand`} className="btn py-3 text-center text-lg">
        Leinwand öffnen
      </Link>
      <Link to="/" className="text-muted mt-4 text-center font-semibold">
        Alle Quizze
      </Link>
    </main>
  )
}
