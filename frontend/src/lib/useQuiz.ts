import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr'
import { useCallback, useEffect, useRef, useState } from 'react'
import type { QuizView, Role } from './types'

/** The view plus the local time it arrived, as the reference point for the countdown. */
export type ReceivedView = QuizView & { receivedAt: number }

const RETRY_MS = 1500

/** SignalR wraps the server's message in technical text; only the message itself is meant for people. */
function readableError(error: unknown) {
  const message = error instanceof Error ? error.message : String(error)
  return message.includes('HubException: ')
    ? message.split('HubException: ')[1]
    : 'Das hat nicht geklappt. Bitte versuch es noch einmal.'
}

/** Keeps a live connection to the quiz, reconnecting for as long as the page is open. */
export function useQuiz(code: string, role: Role, teamId: string | null = null, onTeamGone?: () => void) {
  const [view, setView] = useState<ReceivedView | null>(null)
  const [connected, setConnected] = useState(false)
  const [gone, setGone] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const connectionRef = useRef<HubConnection | null>(null)
  const onTeamGoneRef = useRef(onTeamGone)
  useEffect(() => {
    onTeamGoneRef.current = onTeamGone
  })

  useEffect(() => {
    let disposed = false
    let newest = -1
    const connection = new HubConnectionBuilder()
      .withUrl('/hub')
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: () => RETRY_MS })
      .configureLogging(LogLevel.None)
      .build()
    connectionRef.current = connection

    const accept = (next: QuizView) => {
      if (disposed || next.version < newest) return
      newest = next.version
      setView({ ...next, receivedAt: performance.now() })
    }

    const watch = async () => {
      // The server may have restarted, so versions are only comparable within one connection.
      newest = -1
      try {
        accept(await connection.invoke<QuizView>('Watch', code, role, teamId))
        if (!disposed) setConnected(true)
      } catch (e) {
        if (disposed) return
        if (String(e).includes('HubException')) {
          // The join page finds out whether only the team is gone or the whole quiz.
          if (role === 'team') onTeamGoneRef.current?.()
          else setGone(true)
        }
        else setTimeout(() => !disposed && connection.state === 'Connected' && void watch(), RETRY_MS)
      }
    }

    const start = async () => {
      try {
        await connection.start()
      } catch {
        if (!disposed) setTimeout(() => !disposed && void start(), RETRY_MS)
        return
      }
      if (disposed) void connection.stop()
      else await watch()
    }

    connection.on('view', accept)
    connection.on('teamGone', () => !disposed && onTeamGoneRef.current?.())
    connection.on('quizGone', () => !disposed && setGone(true))
    connection.onreconnecting(() => !disposed && setConnected(false))
    connection.onreconnected(watch)
    void start()

    return () => {
      disposed = true
      setView(null)
      setConnected(false)
      setGone(false)
      if (connection.state === 'Connected') void connection.stop()
    }
  }, [code, role, teamId])

  /** Calls the server. Shows errors to the user and returns undefined in that case. */
  const call = useCallback(async <T = void>(method: string, ...args: unknown[]): Promise<T | undefined> => {
    try {
      const result = await connectionRef.current!.invoke<T>(method, ...args)
      setError(null)
      return result
    } catch (e) {
      setError(readableError(e))
      return undefined
    }
  }, [])

  /** Like `call`, but leaves error handling to the caller. */
  const callOrThrow = useCallback(
    (method: string, ...args: unknown[]) => connectionRef.current!.invoke(method, ...args),
    [],
  )

  const clearError = useCallback(() => setError(null), [])

  return { view, gone, connected, error, clearError, call, callOrThrow }
}

export type Call = ReturnType<typeof useQuiz>['call']
