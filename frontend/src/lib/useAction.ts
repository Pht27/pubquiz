import { useState } from 'react'

/** Tracks a call to the server, to disable its button meanwhile and to tell if it failed. */
export function useAction() {
  const [state, setState] = useState<'idle' | 'busy' | 'failed'>('idle')
  const run = async (action: () => Promise<unknown>) => {
    setState('busy')
    try {
      await action()
      setState('idle')
    } catch {
      setState('failed')
    }
  }
  return { run, busy: state === 'busy', failed: state === 'failed' }
}
