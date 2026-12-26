import { expect, it } from 'vitest'
import { revealMedia } from './media'
import type { Media, Question } from './types'

const image: Media = { type: 'image', url: 'a.jpg' }
const audio: Media = { type: 'audio', url: 'b.mp3' }
const question = (media: Media[], solutionMedia: Media[], hasVideo = false) =>
  ({ media, solutionMedia, solutionVideo: hasVideo ? { id: 'x' } : null }) as Question

it('prefers the media of the solution', () => expect(revealMedia(question([image], [audio]))).toEqual([audio]))
it('falls back to the media of the question', () => expect(revealMedia(question([image], []))).toEqual([image]))
it('keeps only sounds next to a video', () => expect(revealMedia(question([image, audio], [], true))).toEqual([audio]))
