import type { Question } from './types'

/**
 * What the screen shows during the reveal: the question's own media if the solution has none.
 * Next to a YouTube video there is only room for sounds.
 */
export function revealMedia({ media, solutionMedia, solutionVideo }: Question) {
  const shown = solutionMedia.length > 0 ? solutionMedia : media
  return solutionVideo ? shown.filter((m) => m.type === 'audio') : shown
}
