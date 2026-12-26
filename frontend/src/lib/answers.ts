// Chosen options and items travel as "2,5"; see ParseIndexes in backend/Pubquiz.Api/Questions/QuestionKind.cs
export const parseIndexes = (value: string) => (value ? value.split(',').map(Number) : [])
export const joinIndexes = (indexes: number[]) => [...indexes].sort((a, b) => a - b).join(',')
