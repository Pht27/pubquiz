import { Link } from 'react-router-dom'

export function HomePage() {
  return (
    <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center gap-4 p-6">
      <h1 className="font-display text-brass mb-6 text-6xl">Pubquiz</h1>
      <Link to="/team" className="btn-primary text-center text-xl">
        Kapitän werden
      </Link>
      <Link to="/quizmaster" className="btn py-3 text-center text-lg">
        Quizmaster werden
      </Link>
      <Link to="/leinwand" className="btn py-3 text-center text-lg">
        Leinwand öffnen
      </Link>
    </main>
  )
}
