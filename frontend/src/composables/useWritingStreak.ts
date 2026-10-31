import { ref, computed } from 'vue'

const STORAGE_KEY = 'writing-days'
const WORDS_KEY = 'writing-words'

function todayStr() {
  return new Date().toISOString().slice(0, 10)
}

function loadDays(): string[] {
  try { return JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]') } catch { return [] }
}

function loadWordsByDay(): Record<string, number> {
  try { return JSON.parse(localStorage.getItem(WORDS_KEY) ?? '{}') } catch { return {} }
}

const days = ref<string[]>(loadDays())
const wordsByDay = ref<Record<string, number>>(loadWordsByDay())

function recordToday(totalProjectWords?: number) {
  const today = todayStr()
  if (!days.value.includes(today)) {
    days.value = [...days.value, today]
    localStorage.setItem(STORAGE_KEY, JSON.stringify(days.value))
  }
  if (totalProjectWords !== undefined) {
    const prev = wordsByDay.value[today] ?? 0
    if (totalProjectWords > prev) {
      wordsByDay.value = { ...wordsByDay.value, [today]: totalProjectWords }
      localStorage.setItem(WORDS_KEY, JSON.stringify(wordsByDay.value))
    }
  }
}

const wordsThisWeek = computed(() => {
  let total = 0
  const today = new Date()
  for (let i = 0; i < 7; i++) {
    const d = new Date(today)
    d.setDate(d.getDate() - i)
    const key = d.toISOString().slice(0, 10)
    total += wordsByDay.value[key] ?? 0
  }
  return total
})

const streak = computed(() => {
  const set = new Set(days.value)
  const today = todayStr()
  const prev = new Date()
  prev.setDate(prev.getDate() - 1)
  const yesterday = prev.toISOString().slice(0, 10)

  const start = set.has(today) ? today : set.has(yesterday) ? yesterday : null
  if (!start) return 0

  let count = 1
  const cursor = new Date(start)
  for (let i = 0; i < 365; i++) {
    cursor.setDate(cursor.getDate() - 1)
    if (set.has(cursor.toISOString().slice(0, 10))) {
      count++
    } else {
      break
    }
  }
  return count
})

const wroteToday = computed(() => days.value.includes(todayStr()))

export function useWritingStreak() {
  return { streak, wroteToday, wordsThisWeek, recordToday }
}
