/** Splits at the gaps; "___" stands for the next field, "___1" for the first. Mirrors Question.Gaps in the backend. */
export function parseCloze(text: string) {
  let next = 0
  return [...text.matchAll(/([\s\S]*?)(?:___(\d)?|$)/g)]
    .filter((match) => match[0])
    .map((match) => ({
      text: match[1],
      gap: !match[0].slice(match[1].length) ? null : match[2] ? Number(match[2]) - 1 : next++,
    }))
}
