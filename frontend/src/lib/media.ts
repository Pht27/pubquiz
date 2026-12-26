import type { Question } from './types'

/** What the screen shows during the reveal, unless there is a YouTube video: the question's own media if the solution has none. */
export const revealMedia = ({ media, solutionMedia }: Question) => (solutionMedia.length > 0 ? solutionMedia : media)
