import { useEffect } from 'react'

/** Keeps the display on while the page is visible, where the browser supports it. */
export function useWakeLock() {
  useEffect(() => {
    let lock: WakeLockSentinel | undefined
    let disposed = false
    const request = async () => {
      if (document.visibilityState !== 'visible' || !('wakeLock' in navigator)) return
      try {
        lock = await navigator.wakeLock.request('screen')
        if (disposed) void lock.release()
      } catch {
        // Refused, e.g. in battery saver mode. The quiz works without it.
      }
    }
    void request()
    document.addEventListener('visibilitychange', request)
    return () => {
      disposed = true
      document.removeEventListener('visibilitychange', request)
      void lock?.release()
    }
  }, [])
}
