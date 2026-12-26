import type { Call } from '../../lib/hub'
import type { ReceivedView } from '../../lib/useQuiz'

/** Shows the standings on the screen at any time, except when it has them anyway. */
export function StandingsSwitch({ view, call }: { view: ReceivedView; call: Call }) {
  const { teams, phase, standingsShown } = view
  if (teams.length === 0 || phase === 'standings' || phase === 'final') return null
  return (
    <button className={`btn w-full ${standingsShown ? 'border-brass' : ''}`} onClick={() => call('ShowStandings', !standingsShown)}>
      Zwischenstand {standingsShown ? 'ausblenden' : 'einblenden'}
    </button>
  )
}
