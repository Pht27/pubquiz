import { Link } from 'react-router-dom'

export function Loading({ gone = false }: { gone?: boolean }) {
  if (gone)
    return (
      <main className="grid min-h-dvh place-content-center gap-4 p-6 text-center text-xl">
        <p>Dieses Quiz gibt es nicht mehr.</p>
        <Link to="/" className="btn-primary">
          Alle Quizze
        </Link>
      </main>
    )
  return <p className="text-muted grid min-h-dvh place-items-center text-xl">Verbinde …</p>
}

export function Offline({ connected }: { connected: boolean }) {
  if (connected) return null
  return (
    <p role="status" className="bg-wrong text-bottle fixed inset-x-0 top-0 z-20 p-2 text-center font-semibold">
      Verbindung unterbrochen, verbinde neu …
    </p>
  )
}

export function ErrorMessage({ error, onClose }: { error: string | null; onClose: () => void }) {
  if (!error) return null
  return (
    <button
      role="alert"
      onClick={onClose}
      className="bg-wrong text-bottle fixed inset-x-4 top-4 z-30 mx-auto max-w-lg rounded-lg p-3 font-semibold"
    >
      {error} <span aria-hidden>✕</span>
    </button>
  )
}

/** For teams, right where they tapped. */
export function ActionFailed() {
  return <p className="text-wrong font-semibold">Das hat nicht geklappt. Versucht es noch einmal.</p>
}
