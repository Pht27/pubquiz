import { useEffect, useState } from 'react'
import type { ReceivedView } from '../lib/useQuiz'

/** Remaining time of the running timer, with a shrinking bar. Renders nothing without a timer. */
export function Countdown({ view, large = false }: { view: ReceivedView; large?: boolean }) {
  const [now, setNow] = useState(() => performance.now())
  const { timer, receivedAt } = view

  useEffect(() => {
    if (!timer) return
    const interval = setInterval(() => setNow(performance.now()), 100)
    return () => clearInterval(interval)
  }, [timer])

  if (!timer) return null
  const remaining = Math.min(timer.totalMs, Math.max(0, timer.remainingMs - Math.max(0, now - receivedAt)))
  const seconds = Math.ceil(remaining / 1000)
  const urgent = seconds <= 10
  return (
    <div className="flex items-center gap-4" role="timer" aria-label={`Noch ${seconds} Sekunden`}>
      <div className="bg-rail h-3 flex-1 overflow-hidden rounded-full">
        <div
          className={`h-full rounded-full ${urgent ? 'bg-wrong' : 'bg-brass'}`}
          style={{ width: `${(remaining / timer.totalMs) * 100}%` }}
        />
      </div>
      <span
        className={`font-display text-right tabular-nums ${large ? 'min-w-[2.2ch] text-7xl' : 'min-w-[2.5ch] text-3xl'} ${urgent ? 'text-wrong' : 'text-brass'}`}
      >
        {seconds}
      </span>
    </div>
  )
}
