import { expect, it } from 'vitest'
import { parseCloze } from './cloze'

it('numbers the gaps one after the other', () =>
  expect(parseCloze('Durch ___ und ___!')).toEqual([
    { text: 'Durch ', gap: 0 },
    { text: ' und ', gap: 1 },
    { text: '!', gap: null },
  ]))

it('lets a numbered gap occur several times', () =>
  expect(parseCloze('___1 und ___1').map((part) => part.gap)).toEqual([0, 0]))

it('keeps line breaks and text without gaps', () => expect(parseCloze('a\nb')).toEqual([{ text: 'a\nb', gap: null }]))
