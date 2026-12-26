import { useEffect, useRef } from 'react'

/** Runs each command of the quizmaster once. One from before this component appeared must not start any sound. */
export function useCommand<T extends { nonce: number }>(command: T | null, run: (command: T) => void) {
  const handled = useRef(command?.nonce)
  useEffect(() => {
    if (!command || handled.current === command.nonce) return
    handled.current = command.nonce
    run(command)
  }, [command, run])
}
