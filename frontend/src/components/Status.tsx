export function Loading() {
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
