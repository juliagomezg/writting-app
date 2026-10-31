<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { projectsApi, notesApi, charactersApi, referencesApi, chaptersApi, audioApi, sharesApi, snapshotsApi, searchApi } from '../services/api'
import type { CharacterPayload, ReferencePayload } from '../services/api'
import { useDarkMode } from '../composables/useDarkMode'
import { useEditorPrefs, FONTS, SIZES, BG_COLORS, LINE_HEIGHTS } from '../composables/useEditorPrefs'
import { useWritingStreak } from '../composables/useWritingStreak'

const { dark, toggle: toggleDark } = useDarkMode()
const { prefs: editorPrefs, isDarkBg } = useEditorPrefs()
const { streak, recordToday } = useWritingStreak()

// ── Search ─────────────────────────────────────────────
const showSearch = ref(false)
const searchQuery = ref('')
const searchResults = ref<any>(null)
const searchLoading = ref(false)
let searchDebounce: ReturnType<typeof setTimeout> | null = null

function onSearchInput() {
  if (searchDebounce) clearTimeout(searchDebounce)
  if (!searchQuery.value.trim() || searchQuery.value.trim().length < 2) {
    searchResults.value = null
    return
  }
  searchDebounce = setTimeout(async () => {
    searchLoading.value = true
    try {
      searchResults.value = await searchApi.search(projectId.value, searchQuery.value.trim())
    } finally {
      searchLoading.value = false
    }
  }, 350)
}

function openSearch() {
  showSearch.value = true
  searchQuery.value = ''
  searchResults.value = null
}

function closeSearch() {
  showSearch.value = false
  searchQuery.value = ''
  searchResults.value = null
}

function goToChapterFromSearch(id: string) {
  closeSearch()
  tab.value = 'writing'
  const ch = chapters.value.find(c => c.id === id)
  if (ch) selectChapter(ch)
}

// ── Focus mode ─────────────────────────────────────────
const focusMode = ref(false)

function toggleFocus() {
  focusMode.value = !focusMode.value
}

function onKeydown(e: KeyboardEvent) {
  if (e.key === 'Escape' && focusMode.value) focusMode.value = false
}

onMounted(() => document.addEventListener('keydown', onKeydown))
onUnmounted(() => document.removeEventListener('keydown', onKeydown))
const showEditorPrefs = ref(false)

// ── Share / Export ─────────────────────────────────────
const showShareMenu = ref(false)
const copyFeedback = ref(false)
const canShareNative = typeof navigator !== 'undefined' && !!navigator.share

function downloadTxt() {
  triggerDownload(projectsApi.exportTxtUrl(projectId.value))
  showShareMenu.value = false
}

function downloadMd() {
  triggerDownload(projectsApi.exportMdUrl(projectId.value))
  showShareMenu.value = false
}

function triggerDownload(url: string) {
  const a = document.createElement('a')
  a.href = url
  a.download = ''
  a.click()
}

async function copyAllText() {
  const res = await fetch(projectsApi.exportTxtUrl(projectId.value))
  const text = await res.text()
  await navigator.clipboard.writeText(text)
  copyFeedback.value = true
  showShareMenu.value = false
  setTimeout(() => { copyFeedback.value = false }, 2500)
}

async function shareNative() {
  const res = await fetch(projectsApi.exportTxtUrl(projectId.value))
  const blob = await res.blob()
  const title = project.value?.title ?? 'proyecto'
  const file = new File([blob], `${title}.txt`, { type: 'text/plain' })
  showShareMenu.value = false
  try {
    if ((navigator as any).canShare?.({ files: [file] })) {
      await navigator.share({ files: [file], title })
    } else {
      await navigator.share({ title, text: await blob.text() })
    }
  } catch { /* user cancelled */ }
}

const route = useRoute()
const router = useRouter()
const projectId = computed(() => route.params.id as string)

// ── Project ─────────────────────────────────────────────
const project = ref<any>(null)
const stats = ref<any>(null)
const tab = ref<'writing' | 'notes' | 'characters' | 'references' | 'audio' | 'history'>('writing')

// ── Writing ──────────────────────────────────────────────
const chapters = ref<any[]>([])
const activeChapter = ref<any>(null)
const chapterContent = ref('')
const chapterTitle = ref('')
const chapterSynopsis = ref('')
type SaveStatus = 'idle' | 'saving' | 'saved' | 'error'
const saveStatus = ref<SaveStatus>('idle')
const autoSaveTimeout = ref<ReturnType<typeof setTimeout> | null>(null)
let savedFeedbackTimeout: ReturnType<typeof setTimeout> | null = null
const newChapterTitle = ref('')
const showNewChapter = ref(false)
const showSaveVersion = ref(false)
const versionLabel = ref('')
const mobileShowChapters = ref(false)
const savingVersion = ref(false)
const savedVersionFeedback = ref(false)
const showStarters = ref(false)
const currentStarters = ref<string[]>([])
const spellcheckOn = ref(localStorage.getItem('spellcheck') !== 'false')

function toggleSpellcheck() {
  spellcheckOn.value = !spellcheckOn.value
  localStorage.setItem('spellcheck', String(spellcheckOn.value))
}

const allStarters = [
  'La primera vez que lo vio, supo que nada volvería a ser igual.',
  'Era medianoche y alguien tocaba la puerta.',
  'Llevaba tres años sin hablar con su hermano cuando llegó la carta.',
  'La ciudad entera olía a lluvia esa mañana.',
  'Encontró el diario escondido detrás del espejo.',
  'Nunca pensó que mentir una vez le costaría tanto.',
  'El tren partía en veinte minutos y ella todavía no sabía si subirse.',
  'Había algo extraño en los ojos de su vecino nuevo.',
  'La foto en el cajón mostraba una cara que no reconocía.',
  'Todo empezó con una apuesta que nunca debieron hacer.',
  'Le dijeron que el lugar estaba abandonado desde hacía años.',
  'El último mensaje que recibió decía solo: "Lo sé todo."',
  'Mientras ordenaba la casa de su abuela, encontró algo inesperado.',
  'Nunca había tenido miedo de la oscuridad... hasta esa noche.',
  'La voz al teléfono sonaba exactamente igual a la suya.',
  'Había sobrevivido cosas peores. O eso se decía a sí misma.',
  'El mercado olía a especias y a secretos.',
  'Cuando llegó al final del camino, no había vuelta atrás.',
  'Le prometió que no le contaría a nadie.',
  'La lluvia cayó por tres días seguidos, como si el cielo también estuviera de luto.',
  'Tenía exactamente cinco minutos para decidir el resto de su vida.',
  'El niño señaló hacia la esquina y preguntó: "¿Por qué nos sigue?"',
  'Después de años de silencio, ella escribió una sola línea.',
  'La herencia no era dinero. Era mucho más complicado que eso.',
  'El café estaba igual que siempre. Él, no.',
  'Nadie creyó su historia. Eso fue lo que más le dolió.',
  'Las flores en el umbral aparecieron cada lunes durante un mes.',
  'Había un mapa dibujado en el fondo de la caja.',
  'La música sonó y todos en la habitación dejaron de respirar.',
  'Su mejor amiga le dijo la verdad después de diez años.',
]

function openStarters() {
  const shuffled = [...allStarters].sort(() => Math.random() - 0.5)
  currentStarters.value = shuffled.slice(0, 4)
  showStarters.value = true
}

function useStarter(prompt: string) {
  chapterContent.value = chapterContent.value.trim()
    ? chapterContent.value + '\n\n' + prompt + ' '
    : prompt + ' '
  showStarters.value = false
  onContentChange()
}

// ── History ───────────────────────────────────────────────
type SnapshotItem = { type: 'snapshot'; id: string; chapterId: string; chapterTitle: string; label: string; wordCount: number; createdAt: string }
type CommentItem  = { type: 'comment';  id: string; reviewerName: string; content: string; createdAt: string; shareLabel: string }
type TimelineItem = SnapshotItem | CommentItem

const historyItems = ref<TimelineItem[]>([])
const loadingHistory = ref(false)
const showCompareModal = ref(false)
const compareSnapshot = ref<any>(null)
const compareCurrentContent = ref('')
const loadingCompare = ref(false)

async function loadHistory() {
  loadingHistory.value = true
  try {
    const [snaps, comms] = await Promise.all([
      snapshotsApi.list(projectId.value),
      sharesApi.projectComments(projectId.value),
    ])
    const items: TimelineItem[] = [
      ...snaps.map((s: any) => ({ type: 'snapshot' as const, ...s })),
      ...comms.map((c: any) => ({ type: 'comment'  as const, ...c })),
    ]
    items.sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime())
    historyItems.value = items
  } finally {
    loadingHistory.value = false
  }
}

async function saveVersion() {
  if (!activeChapter.value) return
  savingVersion.value = true
  try {
    await flushSave()
    const snap = await snapshotsApi.create(activeChapter.value.id, versionLabel.value)
    versionLabel.value = ''
    showSaveVersion.value = false
    savedVersionFeedback.value = true
    setTimeout(() => { savedVersionFeedback.value = false }, 2500)
    if (tab.value === 'history') historyItems.value.unshift({ type: 'snapshot', ...snap })
  } finally {
    savingVersion.value = false
  }
}

async function openCompare(item: SnapshotItem) {
  showCompareModal.value = true
  loadingCompare.value = true
  compareSnapshot.value = null
  compareCurrentContent.value = ''
  try {
    const [snap, chapter] = await Promise.all([
      snapshotsApi.get(item.id),
      chaptersApi.get(item.chapterId),
    ])
    compareSnapshot.value = snap
    compareCurrentContent.value = chapter.content ?? ''
  } finally {
    loadingCompare.value = false
  }
}

async function deleteSnapshot(id: string) {
  if (!confirm('¿Eliminar esta versión guardada?')) return
  await snapshotsApi.delete(id)
  historyItems.value = historyItems.value.filter(i => i.id !== id)
}

// ── Notes ────────────────────────────────────────────────
const notes = ref<any[]>([])
const showNoteModal = ref(false)
const editingNote = ref<any>(null)
const noteForm = ref({ title: '', content: '' })

// ── Characters ────────────────────────────────────────────
const characters = ref<any[]>([])
const showCharModal = ref(false)
const editingChar = ref<any>(null)
const charForm = ref<CharacterPayload & { name: string }>({ name: '', role: '', description: '', personality: '', backstory: '' })
const uploadingCharImage = ref(false)

// ── References ────────────────────────────────────────────
const references = ref<any[]>([])
const showRefModal = ref(false)
const editingRef = ref<any>(null)
const refForm = ref<ReferencePayload & { title: string }>({ title: '', type: 'text', content: '', url: '' })

// ── Shared drafts / Review ────────────────────────────────
const showReviewModal = ref(false)
const shares = ref<any[]>([])
const newShareLabel = ref('')
const creatingShare = ref(false)
const expandedShareId = ref<string | null>(null)
const shareComments = ref<Record<string, any[]>>({})
const loadingComments = ref<string | null>(null)
const copiedShareId = ref<string | null>(null)

async function openReviewModal() {
  showReviewModal.value = true
  shares.value = await sharesApi.list(projectId.value)
}

async function createShare() {
  if (!newShareLabel.value.trim()) return
  creatingShare.value = true
  try {
    const s = await sharesApi.create(projectId.value, newShareLabel.value)
    shares.value.unshift(s)
    newShareLabel.value = ''
  } finally {
    creatingShare.value = false
  }
}

async function deleteShare(id: string) {
  if (!confirm('¿Eliminar este enlace? Los comentarios también se borrarán.')) return
  await sharesApi.delete(id)
  shares.value = shares.value.filter(s => s.id !== id)
  if (expandedShareId.value === id) expandedShareId.value = null
}

async function toggleShareComments(id: string) {
  if (expandedShareId.value === id) { expandedShareId.value = null; return }
  expandedShareId.value = id
  if (!shareComments.value[id]) {
    loadingComments.value = id
    shareComments.value[id] = await sharesApi.comments(id)
    loadingComments.value = null
  }
}

function reviewUrl(token: string) {
  return `${window.location.origin}/review/${token}`
}

async function copyReviewLink(token: string, id: string) {
  const url = reviewUrl(token)
  try {
    await navigator.clipboard.writeText(url)
  } catch {
    // Fallback for browsers/contexts where clipboard API is restricted
    const el = document.createElement('textarea')
    el.value = url
    el.style.position = 'fixed'
    el.style.opacity = '0'
    document.body.appendChild(el)
    el.select()
    document.execCommand('copy')
    document.body.removeChild(el)
  }
  copiedShareId.value = id
  setTimeout(() => { copiedShareId.value = null }, 2500)
}

// ── Audio ─────────────────────────────────────────────────
const audioNotes = ref<any[]>([])
const uploadingAudio = ref(false)
const recording = ref(false)
const recordingSeconds = ref(0)
let mediaRecorder: MediaRecorder | null = null
let recordingTimer: ReturnType<typeof setInterval> | null = null
const recordingChunks: Blob[] = []

const recordingTime = computed(() => {
  const m = Math.floor(recordingSeconds.value / 60).toString().padStart(2, '0')
  const s = (recordingSeconds.value % 60).toString().padStart(2, '0')
  return `${m}:${s}`
})

// ── Load project ──────────────────────────────────────────
onMounted(async () => {
  await loadProject()
})

watch(tab, async (t) => {
  if (t === 'writing') await loadChapters()
  if (t === 'notes') await loadNotes()
  if (t === 'characters') await loadCharacters()
  if (t === 'references') await loadReferences()
  if (t === 'audio') await loadAudio()
  if (t === 'history') await loadHistory()
})

async function loadProject() {
  project.value = await projectsApi.get(projectId.value)
  stats.value = await projectsApi.stats(projectId.value)
  await loadChapters()
  sessionStartWords.value = totalProjectWords.value
  loadDailyGoal()
}

async function refreshStats() {
  stats.value = await projectsApi.stats(projectId.value)
}

// ── Onboarding ────────────────────────────────────────
const onboardingDone = ref(false)

function dismissOnboarding() {
  onboardingDone.value = true
  localStorage.setItem(`onboarded-${projectId.value}`, 'true')
}

// ── Manuscript ────────────────────────────────────────
const showManuscript = ref(false)
const manuscriptData = ref<any>(null)
const loadingManuscript = ref(false)

async function openManuscript() {
  showManuscript.value = true
  loadingManuscript.value = true
  try {
    manuscriptData.value = await projectsApi.manuscript(projectId.value)
  } finally {
    loadingManuscript.value = false
  }
}

// ── Daily progress ─────────────────────────────────────
const sessionStartWords = ref(0)
const wordsAddedThisSession = computed(() =>
  Math.max(0, totalProjectWords.value - sessionStartWords.value)
)

const DAILY_GOAL_KEY = computed(() => `daily-goal-${projectId.value}`)
const dailyGoal = ref(0)
const showDailyGoalInput = ref(false)
const dailyGoalInput = ref('')

function loadDailyGoal() {
  const v = parseInt(localStorage.getItem(DAILY_GOAL_KEY.value) ?? '0')
  dailyGoal.value = isNaN(v) ? 0 : v
}

function saveDailyGoal() {
  const v = parseInt(dailyGoalInput.value)
  dailyGoal.value = isNaN(v) || v <= 0 ? 0 : v
  localStorage.setItem(DAILY_GOAL_KEY.value, String(dailyGoal.value))
  showDailyGoalInput.value = false
}

// ── Writing ──────────────────────────────────────────────
async function loadChapters() {
  chapters.value = await chaptersApi.list(projectId.value)
  if (!onboardingDone.value) {
    onboardingDone.value = localStorage.getItem(`onboarded-${projectId.value}`) === 'true'
  }
}

async function selectChapter(ch: any) {
  if (autoSaveTimeout.value) {
    clearTimeout(autoSaveTimeout.value)
    if (activeChapter.value) await flushSave()
  }
  const full = await chaptersApi.get(ch.id)
  activeChapter.value = full
  chapterContent.value = full.content
  chapterTitle.value = full.title
  chapterSynopsis.value = full.synopsis ?? ''
  mobileShowChapters.value = false
}

function onContentChange() {
  if (autoSaveTimeout.value) clearTimeout(autoSaveTimeout.value)
  autoSaveTimeout.value = setTimeout(flushSave, 1500)
}

async function flushSave() {
  if (!activeChapter.value) return
  if (savedFeedbackTimeout) clearTimeout(savedFeedbackTimeout)
  saveStatus.value = 'saving'
  try {
    await chaptersApi.update(activeChapter.value.id, {
      title: chapterTitle.value,
      content: chapterContent.value,
      synopsis: chapterSynopsis.value,
    })
    const idx = chapters.value.findIndex(c => c.id === activeChapter.value.id)
    if (idx !== -1) {
      const prevTotal = chapters.value.reduce((s, c) => s + (c.wordCount ?? 0), 0)
      chapters.value[idx].title = chapterTitle.value
      chapters.value[idx].wordCount = chapterContent.value.split(/\s+/).filter(Boolean).length
      checkMilestone(prevTotal, totalProjectWords.value)
    }
    saveStatus.value = 'saved'
    savedFeedbackTimeout = setTimeout(() => { saveStatus.value = 'idle' }, 2500)
    recordToday(totalProjectWords.value)
  } catch {
    saveStatus.value = 'error'
  }
}

async function createChapter() {
  if (!newChapterTitle.value.trim()) return
  const ch = await chaptersApi.create(projectId.value, { title: newChapterTitle.value })
  chapters.value.push(ch)
  newChapterTitle.value = ''
  showNewChapter.value = false
  dismissOnboarding()
  await selectChapter(ch)
  await refreshStats()
}

async function deleteChapter(id: string) {
  if (!confirm('¿Eliminar este capítulo?')) return
  await chaptersApi.delete(id)
  chapters.value = chapters.value.filter(c => c.id !== id)
  if (activeChapter.value?.id === id) {
    activeChapter.value = null
    chapterContent.value = ''
    chapterTitle.value = ''
  }
  await refreshStats()
}

async function moveChapter(id: string, direction: 'up' | 'down') {
  const idx = chapters.value.findIndex(c => c.id === id)
  if (direction === 'up' && idx === 0) return
  if (direction === 'down' && idx === chapters.value.length - 1) return
  const next = [...chapters.value]
  const swap = direction === 'up' ? idx - 1 : idx + 1
  ;[next[idx], next[swap]] = [next[swap], next[idx]]
  chapters.value = next
  await chaptersApi.reorder(projectId.value, next.map(c => c.id))
}

const wordCount = computed(() =>
  chapterContent.value.split(/\s+/).filter(Boolean).length
)

const readingTime = computed(() => {
  const mins = Math.ceil(wordCount.value / 200)
  return wordCount.value === 0 ? '' : mins < 1 ? '<1 min de lectura' : `~${mins} min de lectura`
})

const totalProjectWords = computed(() =>
  chapters.value.reduce((sum, c) => sum + (c.wordCount ?? 0), 0)
)

// ── Milestones ─────────────────────────────────────────
const MILESTONES = [100, 500, 1000, 5000, 10000, 25000, 50000]
const celebration = ref<{ words: number; message: string } | null>(null)

function milestoneMessage(words: number): string {
  const msgs: Record<number, string> = {
    100: 'Las primeras 100 palabras son las más difíciles.',
    500: '¡Media página llena! Vas bien.',
    1000: 'Tu historia ya existe en papel.',
    5000: 'Eso es un capítulo real. Sigue así.',
    10000: 'Estás escribiendo un libro de verdad.',
    25000: 'La mitad de una novela corta. Impresionante.',
    50000: '¡Una novela completa! Eres escritor/a.',
  }
  return msgs[words] ?? `¡${words.toLocaleString()} palabras!`
}

function checkMilestone(prevTotal: number, newTotal: number) {
  const key = `celebrated-${projectId.value}`
  let celebrated: number[] = []
  try { celebrated = JSON.parse(localStorage.getItem(key) ?? '[]') } catch { /**/ }
  for (const m of MILESTONES) {
    if (prevTotal < m && newTotal >= m && !celebrated.includes(m)) {
      celebrated.push(m)
      localStorage.setItem(key, JSON.stringify(celebrated))
      celebration.value = { words: m, message: milestoneMessage(m) }
      setTimeout(() => { celebration.value = null }, 4500)
      return
    }
  }
}

// ── Notes ────────────────────────────────────────────────
async function loadNotes() {
  notes.value = await notesApi.list(projectId.value)
}

function openNoteModal(note?: any) {
  editingNote.value = note ?? null
  noteForm.value = { title: note?.title ?? '', content: note?.content ?? '' }
  showNoteModal.value = true
}

async function saveNote() {
  if (editingNote.value) {
    const updated = await notesApi.update(editingNote.value.id, noteForm.value)
    const idx = notes.value.findIndex(n => n.id === editingNote.value.id)
    if (idx !== -1) notes.value[idx] = updated
  } else {
    const created = await notesApi.create(projectId.value, noteForm.value)
    notes.value.unshift(created)
    await refreshStats()
  }
  showNoteModal.value = false
}

async function deleteNote(id: string) {
  if (!confirm('¿Eliminar esta nota?')) return
  await notesApi.delete(id)
  notes.value = notes.value.filter(n => n.id !== id)
  await refreshStats()
}

// ── Characters ────────────────────────────────────────────
async function loadCharacters() {
  characters.value = await charactersApi.list(projectId.value)
}

function openCharModal(char?: any) {
  editingChar.value = char ?? null
  charForm.value = {
    name: char?.name ?? '',
    role: char?.role ?? '',
    description: char?.description ?? '',
    personality: char?.personality ?? '',
    backstory: char?.backstory ?? '',
  }
  showCharModal.value = true
}

async function saveChar() {
  if (!charForm.value.name.trim()) return
  if (editingChar.value) {
    const updated = await charactersApi.update(editingChar.value.id, charForm.value)
    const idx = characters.value.findIndex(c => c.id === editingChar.value.id)
    if (idx !== -1) characters.value[idx] = updated
  } else {
    const created = await charactersApi.create(projectId.value, charForm.value)
    characters.value.push(created)
    await refreshStats()
  }
  showCharModal.value = false
}

async function deleteChar(id: string) {
  if (!confirm('¿Eliminar este personaje?')) return
  await charactersApi.delete(id)
  characters.value = characters.value.filter(c => c.id !== id)
  await refreshStats()
}

async function onCharImageUpload(e: Event, charId: string) {
  const file = (e.target as HTMLInputElement).files?.[0]
  if (!file) return
  uploadingCharImage.value = true
  try {
    const updated = await charactersApi.uploadImage(charId, file)
    const idx = characters.value.findIndex(c => c.id === charId)
    if (idx !== -1) characters.value[idx] = updated
    if (editingChar.value?.id === charId) editingChar.value = updated
  } finally {
    uploadingCharImage.value = false
    ;(e.target as HTMLInputElement).value = ''
  }
}

// ── References ────────────────────────────────────────────
async function loadReferences() {
  references.value = await referencesApi.list(projectId.value)
}

function openRefModal(ref_?: any) {
  editingRef.value = ref_ ?? null
  refForm.value = {
    title: ref_?.title ?? '',
    type: ref_?.type ?? 'text',
    content: ref_?.content ?? '',
    url: ref_?.url ?? '',
  }
  showRefModal.value = true
}

async function saveRef() {
  if (!refForm.value.title?.trim()) return
  if (editingRef.value) {
    const updated = await referencesApi.update(editingRef.value.id, refForm.value)
    const idx = references.value.findIndex(r => r.id === editingRef.value.id)
    if (idx !== -1) references.value[idx] = updated
  } else {
    const created = await referencesApi.create(projectId.value, refForm.value)
    references.value.unshift(created)
    await refreshStats()
  }
  showRefModal.value = false
}

async function deleteRef(id: string) {
  if (!confirm('¿Eliminar esta referencia?')) return
  await referencesApi.delete(id)
  references.value = references.value.filter(r => r.id !== id)
  await refreshStats()
}

// ── Audio ─────────────────────────────────────────────────
async function loadAudio() {
  audioNotes.value = await audioApi.list(projectId.value)
}

async function onAudioUpload(e: Event) {
  const input = e.target as HTMLInputElement
  const file = input.files?.[0]
  if (!file) return
  uploadingAudio.value = true
  try {
    const created = await audioApi.upload(projectId.value, file)
    audioNotes.value.unshift(created)
    await refreshStats()
  } finally {
    uploadingAudio.value = false
    input.value = ''
  }
}

async function startRecording() {
  try {
    const stream = await navigator.mediaDevices.getUserMedia({ audio: true })
    recordingChunks.length = 0
    recordingSeconds.value = 0
    mediaRecorder = new MediaRecorder(stream)
    mediaRecorder.ondataavailable = (e) => { if (e.data.size > 0) recordingChunks.push(e.data) }
    mediaRecorder.onstop = async () => {
      stream.getTracks().forEach(t => t.stop())
      const blob = new Blob(recordingChunks, { type: 'audio/webm' })
      const file = new File([blob], `grabacion-${Date.now()}.webm`, { type: 'audio/webm' })
      uploadingAudio.value = true
      try {
        const created = await audioApi.upload(projectId.value, file)
        audioNotes.value.unshift(created)
        await refreshStats()
      } finally {
        uploadingAudio.value = false
      }
    }
    mediaRecorder.start()
    recording.value = true
    recordingTimer = setInterval(() => recordingSeconds.value++, 1000)
  } catch {
    alert('No se pudo acceder al micrófono.')
  }
}

function stopRecording() {
  if (mediaRecorder && mediaRecorder.state !== 'inactive') mediaRecorder.stop()
  if (recordingTimer) { clearInterval(recordingTimer); recordingTimer = null }
  recording.value = false
}

async function deleteAudio(id: string) {
  if (!confirm('¿Eliminar esta nota de audio?')) return
  await audioApi.delete(id)
  audioNotes.value = audioNotes.value.filter(a => a.id !== id)
  await refreshStats()
}

// ── Story structure ────────────────────────────────────
const showStructureModal = ref(false)
const creatingStructure = ref(false)

const STRUCTURES = [
  {
    key: '3acts',
    label: '3 Actos',
    description: 'La estructura clásica de toda historia.',
    chapters: ['Acto 1 — Introducción', 'Acto 2 — Nudo', 'Acto 3 — Desenlace'],
  },
  {
    key: 'hero',
    label: 'Viaje del héroe',
    description: 'El arco clásico del protagonista que cambia.',
    chapters: ['El mundo ordinario', 'La llamada a la aventura', 'La prueba', 'La transformación', 'El regreso'],
  },
  {
    key: 'short',
    label: 'Cuento corto',
    description: 'Estructura mínima para una historia breve.',
    chapters: ['Inicio — el gancho', 'Desarrollo — la tensión', 'Cierre — el giro o resolución'],
  },
]

async function applyStructure(structure: typeof STRUCTURES[0]) {
  creatingStructure.value = true
  try {
    for (const title of structure.chapters) {
      const ch = await chaptersApi.create(projectId.value, { title })
      chapters.value.push(ch)
    }
    await refreshStats()
    showStructureModal.value = false
    if (chapters.value.length > 0) await selectChapter(chapters.value[0])
  } finally {
    creatingStructure.value = false
  }
}

const tabs = [
  { key: 'writing', label: 'Escritura', icon: '✍️' },
  { key: 'notes', label: 'Notas', icon: '📝' },
  { key: 'characters', label: 'Personajes', icon: '👤' },
  { key: 'references', label: 'Referencias', icon: '🔗' },
  { key: 'audio', label: 'Audios', icon: '🎙️' },
  { key: 'history', label: 'Historial', icon: '📋' },
] as const
</script>

<template>
  <div class="h-screen flex flex-col bg-stone-50 dark:bg-stone-950 transition-colors">
    <!-- Top bar -->
    <header v-show="!focusMode" class="bg-white dark:bg-stone-900 border-b border-amber-200 dark:border-stone-700 px-6 py-3 flex items-center gap-4 shrink-0">
      <button @click="router.push('/')" class="text-stone-400 hover:text-amber-700 dark:hover:text-amber-500 transition-colors">
        <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 19l-7-7 7-7"/>
        </svg>
      </button>
      <div class="flex-1 min-w-0">
        <h1 class="font-semibold text-amber-900 dark:text-amber-400 text-lg truncate">{{ project?.title ?? '...' }}</h1>
        <div v-if="project?.genre" class="text-xs text-stone-400 dark:text-stone-500">{{ project.genre }}</div>
      </div>
      <!-- Stats bar -->
      <div v-if="stats" class="hidden sm:flex items-center gap-4 text-xs text-stone-400 dark:text-stone-500 shrink-0">
        <div v-if="project?.wordGoal" class="flex items-center gap-2">
          <div class="w-28 h-1.5 bg-stone-200 dark:bg-stone-700 rounded-full overflow-hidden">
            <div
              class="h-full rounded-full transition-all"
              :class="stats.wordCount >= project.wordGoal ? 'bg-emerald-500' : 'bg-amber-500'"
              :style="{ width: Math.min(100, (stats.wordCount / project.wordGoal) * 100) + '%' }"
            />
          </div>
          <span>
            <strong :class="stats.wordCount >= project.wordGoal ? 'text-emerald-600 dark:text-emerald-400' : 'text-stone-600 dark:text-stone-300'">
              {{ stats.wordCount.toLocaleString() }}
            </strong>
            / {{ project.wordGoal.toLocaleString() }}
          </span>
        </div>
        <template v-else>
          <span><strong class="text-stone-600 dark:text-stone-300">{{ stats.wordCount.toLocaleString() }}</strong> palabras</span>
        </template>
        <span><strong class="text-stone-600 dark:text-stone-300">{{ stats.chapters }}</strong> caps.</span>
        <span><strong class="text-stone-600 dark:text-stone-300">{{ stats.characters }}</strong> personajes</span>
      </div>
      <!-- Share / Export menu -->
      <div class="relative shrink-0">
        <button
          @click="showShareMenu = !showShareMenu"
          class="flex items-center gap-1.5 text-sm font-medium text-stone-500 dark:text-stone-400 hover:text-amber-700 dark:hover:text-amber-400 hover:bg-stone-100 dark:hover:bg-stone-800 px-3 py-1.5 rounded-lg transition-colors"
          :class="copyFeedback ? '!text-emerald-600 dark:!text-emerald-400' : ''"
        >
          <svg v-if="!copyFeedback" class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8.684 13.342C8.886 12.938 9 12.482 9 12c0-.482-.114-.938-.316-1.342m0 2.684a3 3 0 110-2.684m0 2.684l6.632 3.316m-6.632-6l6.632-3.316m0 0a3 3 0 105.367-2.684 3 3 0 00-5.367 2.684zm0 9.316a3 3 0 105.368 2.684 3 3 0 00-5.368-2.684z"/>
          </svg>
          <svg v-else class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M5 13l4 4L19 7"/>
          </svg>
          <span class="hidden sm:inline">{{ copyFeedback ? '¡Copiado!' : 'Compartir' }}</span>
        </button>

        <!-- Dropdown -->
        <div
          v-if="showShareMenu"
          class="absolute right-0 top-full mt-2 w-56 bg-white dark:bg-stone-800 border border-stone-200 dark:border-stone-700 rounded-xl shadow-lg overflow-hidden z-50"
        >
          <button
            @click="copyAllText"
            class="w-full flex items-center gap-3 px-4 py-3 text-sm text-stone-700 dark:text-stone-200 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors text-left"
          >
            <svg class="w-4 h-4 text-stone-400 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8 5H6a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2v-1M8 5a2 2 0 002 2h2a2 2 0 002-2M8 5a2 2 0 012-2h2a2 2 0 012 2m0 0h2a2 2 0 012 2v3m2 4H10m0 0l3-3m-3 3l3 3"/>
            </svg>
            Copiar todo el texto
          </button>
          <button
            @click="downloadTxt"
            class="w-full flex items-center gap-3 px-4 py-3 text-sm text-stone-700 dark:text-stone-200 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors text-left border-t border-stone-100 dark:border-stone-700"
          >
            <svg class="w-4 h-4 text-stone-400 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-4l-4 4m0 0l-4-4m4 4V4"/>
            </svg>
            Descargar .txt
          </button>
          <button
            @click="downloadMd"
            class="w-full flex items-center gap-3 px-4 py-3 text-sm text-stone-700 dark:text-stone-200 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors text-left border-t border-stone-100 dark:border-stone-700"
          >
            <svg class="w-4 h-4 text-stone-400 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"/>
            </svg>
            Descargar .md <span class="text-xs text-stone-400 ml-auto">NotebookLM</span>
          </button>
          <button
            v-if="canShareNative"
            @click="shareNative"
            class="w-full flex items-center gap-3 px-4 py-3 text-sm text-stone-700 dark:text-stone-200 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors text-left border-t border-stone-100 dark:border-stone-700"
          >
            <svg class="w-4 h-4 text-stone-400 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M8.684 13.342C8.886 12.938 9 12.482 9 12c0-.482-.114-.938-.316-1.342m0 2.684a3 3 0 110-2.684m0 2.684l6.632 3.316m-6.632-6l6.632-3.316m0 0a3 3 0 105.367-2.684 3 3 0 00-5.367 2.684zm0 9.316a3 3 0 105.368 2.684 3 3 0 00-5.368-2.684z"/>
            </svg>
            Compartir... <span class="text-xs text-stone-400 ml-auto">Drive, etc.</span>
          </button>
          <button
            @click="showShareMenu = false; openReviewModal()"
            class="w-full flex items-center gap-3 px-4 py-3 text-sm text-amber-700 dark:text-amber-400 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors text-left border-t border-stone-100 dark:border-stone-700 font-medium"
          >
            <svg class="w-4 h-4 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M11 5H6a2 2 0 00-2 2v11a2 2 0 002 2h11a2 2 0 002-2v-5m-1.414-9.414a2 2 0 112.828 2.828L11.828 15H9v-2.828l8.586-8.586z"/>
            </svg>
            Enviar para revisión...
          </button>
          <div class="px-4 py-2.5 border-t border-stone-100 dark:border-stone-700 flex items-start gap-2">
            <svg class="w-3.5 h-3.5 text-emerald-500 shrink-0 mt-0.5" fill="currentColor" viewBox="0 0 20 20">
              <path fill-rule="evenodd" d="M2.166 4.999A11.954 11.954 0 0010 1.944 11.954 11.954 0 0017.834 5c.11.65.166 1.32.166 2.001 0 5.225-3.34 9.67-8 11.317C5.34 16.67 2 12.225 2 7c0-.682.057-1.35.166-2.001zm11.541 3.708a1 1 0 00-1.414-1.414L9 10.586 7.707 9.293a1 1 0 00-1.414 1.414l2 2a1 1 0 001.414 0l4-4z" clip-rule="evenodd"/>
            </svg>
            <span class="text-xs text-stone-400 dark:text-stone-500 leading-snug">Tu escritura se guarda automáticamente. Descarga .txt para tener una copia.</span>
          </div>
        </div>
      </div>

      <!-- Search button -->
      <button
        @click="openSearch"
        class="w-8 h-8 flex items-center justify-center rounded-lg text-stone-400 hover:text-stone-600 dark:text-stone-500 dark:hover:text-stone-300 hover:bg-stone-100 dark:hover:bg-stone-800 transition-colors shrink-0"
        title="Buscar en el proyecto"
      >
        <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z"/>
        </svg>
      </button>

      <!-- Dark mode toggle -->
      <button
        @click="toggleDark"
        class="w-8 h-8 flex items-center justify-center rounded-lg text-stone-400 hover:text-stone-600 dark:text-stone-500 dark:hover:text-stone-300 hover:bg-stone-100 dark:hover:bg-stone-800 transition-colors shrink-0"
        :title="dark ? 'Modo claro' : 'Modo oscuro'"
      >
        <svg v-if="dark" class="w-4 h-4" fill="currentColor" viewBox="0 0 20 20">
          <path fill-rule="evenodd" d="M10 2a1 1 0 011 1v1a1 1 0 11-2 0V3a1 1 0 011-1zm4 8a4 4 0 11-8 0 4 4 0 018 0zm-.464 4.95l.707.707a1 1 0 001.414-1.414l-.707-.707a1 1 0 00-1.414 1.414zm2.12-10.607a1 1 0 010 1.414l-.706.707a1 1 0 11-1.414-1.414l.707-.707a1 1 0 011.414 0zM17 11a1 1 0 100-2h-1a1 1 0 100 2h1zm-7 4a1 1 0 011 1v1a1 1 0 11-2 0v-1a1 1 0 011-1zM5.05 6.464A1 1 0 106.465 5.05l-.708-.707a1 1 0 00-1.414 1.414l.707.707zm1.414 8.486l-.707.707a1 1 0 01-1.414-1.414l.707-.707a1 1 0 011.414 1.414zM4 11a1 1 0 100-2H3a1 1 0 000 2h1z" clip-rule="evenodd"/>
        </svg>
        <svg v-else class="w-4 h-4" fill="currentColor" viewBox="0 0 20 20">
          <path d="M17.293 13.293A8 8 0 016.707 2.707a8.001 8.001 0 1010.586 10.586z"/>
        </svg>
      </button>
    </header>

    <!-- Tabs -->
    <nav v-show="!focusMode" class="bg-white dark:bg-stone-900 border-b border-amber-100 dark:border-stone-700 px-6 flex gap-1 shrink-0 overflow-x-auto scrollbar-none">
      <button
        v-for="t in tabs"
        :key="t.key"
        @click="tab = t.key"
        class="px-4 py-3 text-sm font-medium border-b-2 transition-colors whitespace-nowrap shrink-0"
        :class="tab === t.key
          ? 'border-amber-600 text-amber-700 dark:text-amber-400'
          : 'border-transparent text-stone-400 hover:text-stone-600 dark:text-stone-500 dark:hover:text-stone-300'"
      >
        <span class="mr-1.5">{{ t.icon }}</span>{{ t.label }}
      </button>
    </nav>

    <!-- Content -->
    <div class="flex-1 overflow-hidden">

      <!-- ── Writing tab ─────────────────────────────── -->
      <div v-if="tab === 'writing'" class="h-full flex flex-col sm:flex-row">
        <!-- Mobile chapter toggle bar -->
        <div v-show="!focusMode" class="sm:hidden flex items-center justify-between bg-stone-800 border-b border-stone-700 px-4 py-2 shrink-0">
          <button
            @click="mobileShowChapters = !mobileShowChapters"
            class="flex items-center gap-2 text-stone-300 text-sm font-medium"
          >
            <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 6h16M4 12h16M4 18h16"/>
            </svg>
            Capítulos
          </button>
          <span class="text-stone-400 text-xs truncate max-w-[60vw]">{{ activeChapter?.title || 'Sin capítulo seleccionado' }}</span>
        </div>

        <!-- Chapter sidebar -->
        <div
          v-show="!focusMode"
          class="bg-stone-800 dark:bg-stone-900 flex flex-col shrink-0 border-r border-stone-700"
          :class="mobileShowChapters ? 'flex w-full sm:w-60' : 'hidden sm:flex sm:w-60'"
        >
          <div class="p-4 border-b border-stone-700 flex items-center justify-between">
            <span class="text-stone-300 text-xs font-semibold uppercase tracking-wider">Capítulos</span>
            <div class="flex items-center gap-2">
              <button
                @click="showStructureModal = true"
                class="text-stone-500 hover:text-amber-400 transition-colors"
                title="Usar plantilla de estructura"
              >
                <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 6h16M4 10h16M4 14h10M4 18h6"/>
                </svg>
              </button>
              <button
                @click="downloadTxt()"
                class="text-stone-500 hover:text-stone-300 transition-colors"
                title="Exportar como .txt"
              >
                <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-4l-4 4m0 0l-4-4m4 4V4"/>
                </svg>
              </button>
              <button
                @click="showNewChapter = true"
                class="text-amber-400 hover:text-amber-300 transition-colors"
                title="Nuevo capítulo"
              >
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4"/>
                </svg>
              </button>
            </div>
          </div>

          <!-- New chapter input -->
          <div v-if="showNewChapter" class="p-3 border-b border-stone-700">
            <input
              v-model="newChapterTitle"
              class="w-full bg-stone-700 text-stone-200 text-sm rounded px-2 py-1.5 focus:outline-none focus:ring-1 focus:ring-amber-500"
              placeholder="Título del capítulo"
              autofocus
              @keydown.enter="createChapter"
              @keydown.escape="showNewChapter = false"
            />
            <div class="flex gap-1 mt-2">
              <button @click="createChapter" class="flex-1 bg-amber-600 text-white text-xs py-1 rounded hover:bg-amber-700 transition-colors">Crear</button>
              <button @click="showNewChapter = false" class="flex-1 bg-stone-600 text-stone-300 text-xs py-1 rounded hover:bg-stone-500 transition-colors">Cancelar</button>
            </div>
          </div>

          <div class="flex-1 overflow-y-auto">
            <div
              v-for="ch in chapters"
              :key="ch.id"
              @click="selectChapter(ch)"
              class="group px-4 py-3 cursor-pointer border-b border-stone-700/50 transition-colors"
              :class="activeChapter?.id === ch.id ? 'bg-amber-900/30 border-l-2 border-l-amber-500' : 'hover:bg-stone-700/50'"
            >
              <div class="text-stone-200 text-sm font-medium truncate">{{ ch.title }}</div>
              <div v-if="ch.synopsis" class="text-stone-500 text-xs mt-0.5 line-clamp-2 leading-snug">{{ ch.synopsis }}</div>
              <div class="flex items-center justify-between mt-1">
                <span class="text-stone-500 text-xs">{{ ch.wordCount.toLocaleString() }} pal.</span>
                <div class="flex items-center gap-1 opacity-0 group-hover:opacity-100 transition-all">
                  <button
                    @click.stop="moveChapter(ch.id, 'up')"
                    :disabled="chapters.indexOf(ch) === 0"
                    class="text-stone-400 hover:text-stone-200 disabled:opacity-20 disabled:cursor-not-allowed transition-colors"
                    title="Subir"
                  >
                    <svg class="w-3 h-3" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                      <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M5 15l7-7 7 7"/>
                    </svg>
                  </button>
                  <button
                    @click.stop="moveChapter(ch.id, 'down')"
                    :disabled="chapters.indexOf(ch) === chapters.length - 1"
                    class="text-stone-400 hover:text-stone-200 disabled:opacity-20 disabled:cursor-not-allowed transition-colors"
                    title="Bajar"
                  >
                    <svg class="w-3 h-3" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                      <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.5" d="M19 9l-7 7-7-7"/>
                    </svg>
                  </button>
                  <button
                    @click.stop="deleteChapter(ch.id)"
                    class="text-red-400 hover:text-red-300 transition-colors ml-0.5"
                    title="Eliminar capítulo"
                  >
                    <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                      <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16"/>
                    </svg>
                  </button>
                </div>
              </div>
            </div>
            <div v-if="chapters.length === 0" class="px-4 py-8 text-stone-500 text-sm text-center">
              Aún no hay capítulos.<br/>Crea el primero.
            </div>
          </div>
        </div>

        <!-- Editor -->
        <div class="flex-1 flex flex-col overflow-hidden transition-colors" :style="{ background: editorPrefs.bg }">
          <div v-if="activeChapter" class="flex-1 flex flex-col p-6 gap-3 overflow-hidden">
            <div class="flex items-center gap-4">
              <input
                v-model="chapterTitle"
                @input="onContentChange"
                class="flex-1 text-xl font-semibold bg-transparent border-b border-transparent focus:border-amber-400 focus:outline-none pb-1 transition-colors"
                :style="{ color: isDarkBg() ? '#e7e5e4' : '', fontFamily: editorPrefs.font }"
                placeholder="Título del capítulo"
              />
              <div class="flex items-center gap-3 shrink-0">
                <span v-if="saveStatus === 'saving'" class="text-xs text-stone-400">Guardando...</span>
                <span v-else-if="saveStatus === 'saved'" class="text-xs text-emerald-500 font-medium transition-opacity">✓ Guardado</span>
                <button
                  v-else-if="saveStatus === 'error'"
                  @click="flushSave"
                  class="text-xs text-red-500 hover:text-red-700 font-medium underline"
                >Error al guardar · Reintentar</button>
                <span class="text-xs text-stone-300 dark:text-stone-600 hidden sm:inline">{{ wordCount.toLocaleString() }} pal.</span>
                <span v-if="readingTime" class="text-xs text-stone-300 dark:text-stone-600 hidden sm:inline">{{ readingTime }}</span>
                <button
                  @click="showEditorPrefs = !showEditorPrefs"
                  class="text-xs font-medium transition-colors border px-2.5 py-1 rounded-lg"
                  :class="showEditorPrefs
                    ? 'bg-amber-700 text-white border-amber-700'
                    : 'text-stone-400 dark:text-stone-600 border-stone-200 dark:border-stone-700 hover:text-stone-600 dark:hover:text-stone-400'"
                  title="Personalizar editor"
                >Aa</button>
                <button
                  @click="toggleSpellcheck"
                  class="text-xs font-medium transition-colors border px-2.5 py-1 rounded-lg"
                  :class="spellcheckOn
                    ? 'text-emerald-600 dark:text-emerald-500 border-emerald-200 dark:border-emerald-800'
                    : 'text-stone-400 dark:text-stone-600 border-stone-200 dark:border-stone-700 hover:text-stone-600 dark:hover:text-stone-400'"
                  :title="spellcheckOn ? 'Desactivar corrector' : 'Activar corrector ortográfico'"
                >ABC</button>
                <button
                  @click="showStarters ? showStarters = false : openStarters()"
                  class="text-xs text-amber-600 dark:text-amber-500 hover:text-amber-800 dark:hover:text-amber-400 font-medium transition-colors border border-amber-200 dark:border-amber-800 hover:border-amber-400 dark:hover:border-amber-600 px-2.5 py-1 rounded-lg"
                  title="Sugerencias para empezar"
                >✨ Inspiración</button>
                <button
                  @click="showSaveVersion = !showSaveVersion"
                  class="text-xs font-medium transition-colors border px-2.5 py-1 rounded-lg"
                  :class="savedVersionFeedback
                    ? 'text-emerald-600 dark:text-emerald-500 border-emerald-200 dark:border-emerald-800'
                    : showSaveVersion
                      ? 'bg-stone-700 text-white border-stone-700'
                      : 'text-stone-400 dark:text-stone-600 border-stone-200 dark:border-stone-700 hover:text-stone-600 dark:hover:text-stone-400'"
                  title="Guardar versión"
                >{{ savedVersionFeedback ? '✓ Versión guardada' : '📷 Versión' }}</button>
                <button
                  @click="toggleFocus"
                  class="text-xs font-medium transition-colors border px-2.5 py-1 rounded-lg text-stone-400 dark:text-stone-600 border-stone-200 dark:border-stone-700 hover:text-stone-600 dark:hover:text-stone-400"
                  title="Modo enfoque (Esc para salir)"
                >⛶ Enfoque</button>
                <button
                  @click="openManuscript"
                  class="text-xs font-medium transition-colors border px-2.5 py-1 rounded-lg text-stone-400 dark:text-stone-600 border-stone-200 dark:border-stone-700 hover:text-stone-600 dark:hover:text-stone-400"
                  title="Leer manuscrito completo"
                >📖 Leer</button>
                <button
                  v-if="wordsAddedThisSession > 0 || dailyGoal > 0"
                  @click="showDailyGoalInput = !showDailyGoalInput"
                  class="text-xs font-medium transition-colors border px-2.5 py-1 rounded-lg"
                  :class="wordsAddedThisSession >= dailyGoal && dailyGoal > 0
                    ? 'text-emerald-600 dark:text-emerald-500 border-emerald-200 dark:border-emerald-800'
                    : wordsAddedThisSession > 0
                      ? 'text-amber-600 dark:text-amber-500 border-amber-200 dark:border-amber-800'
                      : 'text-stone-400 dark:text-stone-600 border-stone-200 dark:border-stone-700'"
                  title="Progreso de hoy"
                >
                  <span v-if="wordsAddedThisSession > 0">+{{ wordsAddedThisSession.toLocaleString() }} hoy</span>
                  <span v-else>Meta diaria</span>
                </button>
              </div>
            </div>

            <!-- Focus mode exit bar -->
            <div v-if="focusMode" class="flex items-center justify-between shrink-0 py-1">
              <span v-if="streak >= 2" class="text-xs text-amber-600 dark:text-amber-500 font-medium">🔥 {{ streak }} días seguidos</span>
              <span v-else class="text-xs text-stone-400"></span>
              <button
                @click="focusMode = false"
                class="text-xs text-stone-400 hover:text-stone-600 dark:hover:text-stone-300 transition-colors border border-stone-200 dark:border-stone-700 px-2.5 py-1 rounded-lg"
              >Esc — Salir del enfoque</button>
            </div>

            <!-- Synopsis field -->
            <textarea
              v-model="chapterSynopsis"
              @input="onContentChange"
              rows="1"
              class="resize-none bg-transparent focus:outline-none text-xs leading-relaxed shrink-0 border-b border-transparent focus:border-stone-200 dark:focus:border-stone-700 transition-colors"
              :style="{ color: isDarkBg() ? '#a8a29e' : '#a8a29e', fontFamily: editorPrefs.font }"
              placeholder="Sinopsis del capítulo (opcional)..."
            />

            <!-- Editor prefs panel -->
            <div v-if="showEditorPrefs" class="bg-stone-100 dark:bg-stone-800 border border-stone-200 dark:border-stone-700 rounded-xl p-4 shrink-0 space-y-3">
              <div class="flex items-center gap-2 flex-wrap">
                <span class="text-xs font-medium text-stone-400 w-16 shrink-0">Fuente</span>
                <button
                  v-for="f in FONTS" :key="f.value"
                  @click="editorPrefs.font = f.value"
                  class="text-xs px-2.5 py-1 rounded-lg border transition-colors"
                  :class="editorPrefs.font === f.value
                    ? 'bg-amber-700 text-white border-amber-700'
                    : 'bg-white dark:bg-stone-700 text-stone-600 dark:text-stone-300 border-stone-200 dark:border-stone-600 hover:border-amber-400'"
                  :style="{ fontFamily: f.value }"
                >{{ f.label }}</button>
              </div>
              <div class="flex items-center gap-2 flex-wrap">
                <span class="text-xs font-medium text-stone-400 w-16 shrink-0">Tamaño</span>
                <button
                  v-for="s in SIZES" :key="s.value"
                  @click="editorPrefs.size = s.value"
                  class="text-xs px-2.5 py-1 rounded-lg border transition-colors"
                  :class="editorPrefs.size === s.value
                    ? 'bg-amber-700 text-white border-amber-700'
                    : 'bg-white dark:bg-stone-700 text-stone-600 dark:text-stone-300 border-stone-200 dark:border-stone-600 hover:border-amber-400'"
                >{{ s.label }}</button>
              </div>
              <div class="flex items-center gap-2 flex-wrap">
                <span class="text-xs font-medium text-stone-400 w-16 shrink-0">Fondo</span>
                <button
                  v-for="c in BG_COLORS" :key="c.value"
                  @click="editorPrefs.bg = c.value"
                  class="w-7 h-7 rounded-full border-2 transition-all hover:scale-110"
                  :class="editorPrefs.bg === c.value ? 'border-amber-500 scale-110' : 'border-stone-300 dark:border-stone-600'"
                  :style="{ background: c.value }"
                  :title="c.label"
                />
              </div>
              <div class="flex items-center gap-2 flex-wrap">
                <span class="text-xs font-medium text-stone-400 w-16 shrink-0">Espaciado</span>
                <button
                  v-for="l in LINE_HEIGHTS" :key="l.value"
                  @click="editorPrefs.lineHeight = l.value"
                  class="text-xs px-2.5 py-1 rounded-lg border transition-colors"
                  :class="editorPrefs.lineHeight === l.value
                    ? 'bg-amber-700 text-white border-amber-700'
                    : 'bg-white dark:bg-stone-700 text-stone-600 dark:text-stone-300 border-stone-200 dark:border-stone-600 hover:border-amber-400'"
                >{{ l.label }}</button>
              </div>
            </div>

            <!-- Save version panel -->
            <div v-if="showSaveVersion" class="bg-stone-50 dark:bg-stone-800 border border-stone-200 dark:border-stone-700 rounded-xl p-4 shrink-0 flex gap-2 items-center">
              <input
                v-model="versionLabel"
                class="flex-1 border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500"
                placeholder="Ej: Borrador inicial, antes de revisión de Ana"
                @keydown.enter="saveVersion"
                @keydown.escape="showSaveVersion = false"
              />
              <button
                @click="saveVersion"
                :disabled="savingVersion"
                class="bg-amber-700 hover:bg-amber-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors whitespace-nowrap"
              >{{ savingVersion ? '...' : 'Guardar versión' }}</button>
              <button @click="showSaveVersion = false" class="text-stone-400 hover:text-stone-600 dark:hover:text-stone-300 text-lg leading-none transition-colors">✕</button>
            </div>

            <!-- Daily goal panel -->
            <div v-if="showDailyGoalInput" class="bg-stone-50 dark:bg-stone-800 border border-stone-200 dark:border-stone-700 rounded-xl p-4 shrink-0 space-y-2">
              <div class="flex items-center justify-between">
                <span class="text-xs font-medium text-stone-500 dark:text-stone-400">Meta de palabras para hoy</span>
                <button @click="showDailyGoalInput = false" class="text-stone-400 hover:text-stone-600 dark:hover:text-stone-300 text-sm transition-colors leading-none">✕</button>
              </div>
              <div v-if="dailyGoal > 0" class="space-y-1">
                <div class="flex items-center justify-between text-xs">
                  <span class="text-stone-500 dark:text-stone-400">{{ wordsAddedThisSession.toLocaleString() }} / {{ dailyGoal.toLocaleString() }} palabras esta sesión</span>
                  <span :class="wordsAddedThisSession >= dailyGoal ? 'text-emerald-600 dark:text-emerald-400 font-semibold' : 'text-stone-400'">
                    {{ wordsAddedThisSession >= dailyGoal ? '¡Meta lograda! 🎉' : Math.round((wordsAddedThisSession / dailyGoal) * 100) + '%' }}
                  </span>
                </div>
                <div class="w-full h-1.5 bg-stone-200 dark:bg-stone-700 rounded-full overflow-hidden">
                  <div
                    class="h-full rounded-full transition-all"
                    :class="wordsAddedThisSession >= dailyGoal ? 'bg-emerald-500' : 'bg-amber-500'"
                    :style="{ width: Math.min(100, dailyGoal > 0 ? (wordsAddedThisSession / dailyGoal) * 100 : 0) + '%' }"
                  />
                </div>
              </div>
              <div class="flex gap-2 items-center">
                <input
                  v-model="dailyGoalInput"
                  type="number"
                  min="1"
                  class="flex-1 border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-1.5 text-sm focus:outline-none focus:border-amber-500"
                  :placeholder="dailyGoal > 0 ? `Meta actual: ${dailyGoal}` : 'Ej: 500'"
                  @keydown.enter="saveDailyGoal"
                  @keydown.escape="showDailyGoalInput = false"
                />
                <button
                  @click="saveDailyGoal"
                  class="bg-amber-700 hover:bg-amber-800 text-white text-xs font-medium px-3 py-1.5 rounded-lg transition-colors whitespace-nowrap"
                >{{ dailyGoal > 0 ? 'Cambiar' : 'Fijar meta' }}</button>
                <button
                  v-if="dailyGoal > 0"
                  @click="dailyGoalInput = '0'; saveDailyGoal()"
                  class="text-xs text-stone-400 hover:text-red-500 transition-colors whitespace-nowrap"
                >Quitar</button>
              </div>
            </div>

            <!-- Starters panel -->
            <div v-if="showStarters" class="bg-amber-50 dark:bg-stone-800 border border-amber-200 dark:border-stone-700 rounded-xl p-4 shrink-0">
              <div class="flex items-center justify-between mb-3">
                <span class="text-xs font-semibold text-amber-700 dark:text-amber-500 uppercase tracking-wider">¿Por dónde empezar?</span>
                <button
                  @click="openStarters"
                  class="text-xs text-stone-400 hover:text-stone-600 dark:hover:text-stone-300 transition-colors"
                >Ver otros →</button>
              </div>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-2">
                <button
                  v-for="(s, i) in currentStarters"
                  :key="i"
                  @click="useStarter(s)"
                  class="text-left text-sm text-stone-600 dark:text-stone-300 bg-white dark:bg-stone-700 hover:bg-amber-100 dark:hover:bg-stone-600 border border-amber-100 dark:border-stone-600 rounded-lg px-3 py-2.5 transition-colors leading-snug"
                >
                  {{ s }}
                </button>
              </div>
            </div>

            <textarea
              v-model="chapterContent"
              @input="onContentChange"
              :spellcheck="spellcheckOn"
              lang="es"
              class="flex-1 resize-none focus:outline-none leading-relaxed bg-transparent transition-colors"
              :style="{
                fontFamily: editorPrefs.font,
                fontSize: editorPrefs.size + 'px',
                lineHeight: editorPrefs.lineHeight,
                color: isDarkBg() ? '#e7e5e4' : '',
              }"
              placeholder="Empieza a escribir aquí..."
            />
          </div>
          <!-- Onboarding: no chapters yet -->
          <div v-else-if="chapters.length === 0 && !onboardingDone" class="flex-1 overflow-y-auto flex items-center justify-center p-6">
            <div class="max-w-sm w-full">
              <div class="text-center mb-6">
                <div class="text-5xl mb-3">✍️</div>
                <h2 class="text-xl font-semibold text-amber-900 dark:text-amber-400">¡Tu historia empieza aquí!</h2>
                <p class="text-sm text-stone-400 dark:text-stone-500 mt-2">Elige cómo quieres comenzar tu proyecto.</p>
              </div>

              <div class="space-y-3">
                <!-- Option 1: blank chapter -->
                <button
                  @click="showNewChapter = true"
                  class="w-full flex items-start gap-4 bg-white dark:bg-stone-800 border-2 border-amber-200 dark:border-amber-800/50 hover:border-amber-500 dark:hover:border-amber-600 rounded-xl p-4 text-left transition-colors group"
                >
                  <div class="w-9 h-9 rounded-lg bg-amber-100 dark:bg-amber-900/30 flex items-center justify-center text-lg shrink-0">📄</div>
                  <div>
                    <div class="font-medium text-stone-800 dark:text-stone-100 text-sm group-hover:text-amber-800 dark:group-hover:text-amber-400 transition-colors">Empezar desde cero</div>
                    <div class="text-xs text-stone-400 dark:text-stone-500 mt-0.5">Crea un capítulo en blanco y escribe lo que quieras.</div>
                  </div>
                </button>

                <!-- Option 2: structure template -->
                <button
                  @click="showStructureModal = true"
                  class="w-full flex items-start gap-4 bg-white dark:bg-stone-800 border-2 border-stone-100 dark:border-stone-700 hover:border-amber-400 dark:hover:border-amber-700 rounded-xl p-4 text-left transition-colors group"
                >
                  <div class="w-9 h-9 rounded-lg bg-stone-100 dark:bg-stone-700 flex items-center justify-center text-lg shrink-0">📋</div>
                  <div>
                    <div class="font-medium text-stone-800 dark:text-stone-100 text-sm group-hover:text-amber-800 dark:group-hover:text-amber-400 transition-colors">Usar una estructura</div>
                    <div class="text-xs text-stone-400 dark:text-stone-500 mt-0.5">3 Actos, Viaje del héroe, Cuento corto — los capítulos se crean solos.</div>
                  </div>
                </button>
              </div>

              <!-- What else is in the app -->
              <div class="mt-6 bg-stone-50 dark:bg-stone-800/50 rounded-xl p-4">
                <p class="text-xs font-medium text-stone-400 dark:text-stone-500 uppercase tracking-wider mb-2">También tienes disponible</p>
                <div class="flex flex-wrap gap-2">
                  <span class="text-xs text-stone-500 dark:text-stone-400 bg-white dark:bg-stone-700 border border-stone-100 dark:border-stone-600 px-2.5 py-1 rounded-full">📝 Notas de ideas</span>
                  <span class="text-xs text-stone-500 dark:text-stone-400 bg-white dark:bg-stone-700 border border-stone-100 dark:border-stone-600 px-2.5 py-1 rounded-full">👤 Fichas de personajes</span>
                  <span class="text-xs text-stone-500 dark:text-stone-400 bg-white dark:bg-stone-700 border border-stone-100 dark:border-stone-600 px-2.5 py-1 rounded-full">🔗 Referencias</span>
                  <span class="text-xs text-stone-500 dark:text-stone-400 bg-white dark:bg-stone-700 border border-stone-100 dark:border-stone-600 px-2.5 py-1 rounded-full">🎙️ Notas de voz</span>
                </div>
              </div>

              <button
                @click="dismissOnboarding"
                class="mt-4 w-full text-xs text-stone-300 dark:text-stone-600 hover:text-stone-500 dark:hover:text-stone-400 transition-colors text-center"
              >Ya sé cómo funciona →</button>
            </div>
          </div>

          <!-- Regular empty state: chapters exist but none selected -->
          <div v-else class="flex-1 flex items-center justify-center text-stone-400 dark:text-stone-600">
            <div class="text-center">
              <div class="text-4xl mb-3">📄</div>
              <p class="text-sm">Selecciona un capítulo para comenzar</p>
            </div>
          </div>
        </div>
      </div>

      <!-- ── Notes tab ──────────────────────────────── -->
      <div v-else-if="tab === 'notes'" class="h-full overflow-y-auto p-6">
        <div class="max-w-4xl mx-auto">
          <div class="flex items-center justify-between mb-6">
            <h2 class="text-lg font-semibold text-stone-700 dark:text-stone-300">Notas</h2>
            <button
              @click="openNoteModal()"
              class="bg-amber-700 hover:bg-amber-800 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
            >
              + Nueva nota
            </button>
          </div>
          <div v-if="notes.length === 0" class="text-center py-16 text-stone-400 dark:text-stone-500">
            <div class="text-4xl mb-3">📝</div>
            <p>Aquí van tus apuntes e ideas sueltas.</p>
          </div>
          <div v-else class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
            <div
              v-for="n in notes"
              :key="n.id"
              class="bg-white dark:bg-stone-800 rounded-xl border border-amber-100 dark:border-stone-700 shadow-sm p-4 flex flex-col gap-2"
            >
              <h3 class="font-semibold text-stone-700 dark:text-stone-200 text-sm">{{ n.title }}</h3>
              <p class="text-stone-500 dark:text-stone-400 text-sm leading-relaxed flex-1 line-clamp-5 whitespace-pre-wrap">{{ n.content }}</p>
              <div class="flex gap-2 pt-1 border-t border-stone-50 dark:border-stone-700">
                <button @click="openNoteModal(n)" class="text-xs text-amber-600 dark:text-amber-500 hover:text-amber-800 dark:hover:text-amber-400 font-medium transition-colors">Editar</button>
                <button @click="deleteNote(n.id)" class="text-xs text-red-300 hover:text-red-500 transition-colors ml-auto">Eliminar</button>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- ── Characters tab ─────────────────────────── -->
      <div v-else-if="tab === 'characters'" class="h-full overflow-y-auto p-6">
        <div class="max-w-4xl mx-auto">
          <div class="flex items-center justify-between mb-6">
            <h2 class="text-lg font-semibold text-stone-700 dark:text-stone-300">Personajes</h2>
            <button
              @click="openCharModal()"
              class="bg-amber-700 hover:bg-amber-800 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
            >
              + Nuevo personaje
            </button>
          </div>
          <div v-if="characters.length === 0" class="text-center py-16 text-stone-400 dark:text-stone-500">
            <div class="text-4xl mb-3">👤</div>
            <p>Construye los personajes de tu historia aquí.</p>
          </div>
          <div v-else class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
            <div
              v-for="c in characters"
              :key="c.id"
              class="bg-white dark:bg-stone-800 rounded-xl border border-amber-100 dark:border-stone-700 shadow-sm overflow-hidden"
            >
              <div class="bg-gradient-to-br from-amber-50 to-amber-100 dark:from-stone-700 dark:to-stone-700 p-4 flex items-center gap-3">
                <div class="w-12 h-12 rounded-full overflow-hidden shrink-0 bg-amber-700 flex items-center justify-center">
                  <img
                    v-if="c.imagePath"
                    :src="charactersApi.imageUrl(c.id)"
                    :alt="c.name"
                    class="w-full h-full object-cover"
                  />
                  <span v-else class="text-white font-bold text-lg">{{ c.name[0]?.toUpperCase() }}</span>
                </div>
                <div>
                  <div class="font-semibold text-stone-800 dark:text-stone-100">{{ c.name }}</div>
                  <div v-if="c.role" class="text-xs text-amber-600 dark:text-amber-400 font-medium">{{ c.role }}</div>
                </div>
              </div>
              <div class="p-4 space-y-2">
                <p v-if="c.description" class="text-sm text-stone-500 dark:text-stone-400 line-clamp-3">{{ c.description }}</p>
                <div v-if="c.personality" class="text-xs text-stone-400 dark:text-stone-500">
                  <span class="font-medium text-stone-500 dark:text-stone-400">Personalidad:</span> {{ c.personality }}
                </div>
                <div class="flex gap-2 pt-2 border-t border-stone-50 dark:border-stone-700">
                  <button @click="openCharModal(c)" class="text-xs text-amber-600 dark:text-amber-500 hover:text-amber-800 dark:hover:text-amber-400 font-medium transition-colors">Editar</button>
                  <button @click="deleteChar(c.id)" class="text-xs text-red-300 hover:text-red-500 transition-colors ml-auto">Eliminar</button>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- ── References tab ─────────────────────────── -->
      <div v-else-if="tab === 'references'" class="h-full overflow-y-auto p-6">
        <div class="max-w-4xl mx-auto">
          <div class="flex items-center justify-between mb-6">
            <h2 class="text-lg font-semibold text-stone-700 dark:text-stone-300">Referencias</h2>
            <button
              @click="openRefModal()"
              class="bg-amber-700 hover:bg-amber-800 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
            >
              + Nueva referencia
            </button>
          </div>
          <div v-if="references.length === 0" class="text-center py-16 text-stone-400 dark:text-stone-500">
            <div class="text-4xl mb-3">🔗</div>
            <p>Guarda citas, enlaces o notas de investigación aquí.</p>
          </div>
          <div v-else class="space-y-3">
            <div
              v-for="r in references"
              :key="r.id"
              class="bg-white dark:bg-stone-800 rounded-xl border border-amber-100 dark:border-stone-700 shadow-sm p-4 flex gap-4"
            >
              <div class="shrink-0 w-8 h-8 rounded-lg flex items-center justify-center text-sm"
                :class="r.type === 'url' ? 'bg-blue-50 dark:bg-blue-900/20 text-blue-500' : 'bg-amber-50 dark:bg-stone-700 text-amber-600'"
              >
                {{ r.type === 'url' ? '🌐' : '📄' }}
              </div>
              <div class="flex-1 min-w-0">
                <div class="flex items-center gap-2">
                  <h3 class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ r.title }}</h3>
                  <span class="text-xs px-1.5 py-0.5 rounded-full font-medium"
                    :class="r.type === 'url' ? 'bg-blue-50 dark:bg-blue-900/20 text-blue-500' : 'bg-amber-50 dark:bg-stone-700 text-amber-600 dark:text-amber-400'"
                  >{{ r.type === 'url' ? 'Enlace' : 'Texto' }}</span>
                </div>
                <p v-if="r.content" class="text-sm text-stone-500 dark:text-stone-400 mt-1 line-clamp-2">{{ r.content }}</p>
                <a v-if="r.url" :href="r.url" target="_blank" class="text-xs text-blue-500 hover:underline mt-1 block truncate">{{ r.url }}</a>
              </div>
              <div class="shrink-0 flex flex-col gap-1">
                <button @click="openRefModal(r)" class="text-xs text-amber-600 dark:text-amber-500 hover:text-amber-800 dark:hover:text-amber-400 font-medium transition-colors">Editar</button>
                <button @click="deleteRef(r.id)" class="text-xs text-red-300 hover:text-red-500 transition-colors">Eliminar</button>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- ── History tab ─────────────────────────────── -->
      <div v-else-if="tab === 'history'" class="h-full overflow-y-auto p-6">
        <div class="max-w-2xl mx-auto">
          <div class="mb-6">
            <h2 class="text-lg font-semibold text-stone-700 dark:text-stone-300">Historial del proyecto</h2>
            <p class="text-sm text-stone-400 dark:text-stone-500 mt-1">Versiones guardadas de capítulos y comentarios recibidos de lectores.</p>
          </div>
          <div v-if="loadingHistory" class="text-center py-16 text-stone-400 dark:text-stone-500">
            <p class="text-sm">Cargando historial...</p>
          </div>
          <div v-else-if="historyItems.length === 0" class="text-center py-16 text-stone-400 dark:text-stone-500">
            <div class="text-4xl mb-3">📋</div>
            <p>Aún no hay nada en el historial.</p>
            <p class="text-sm mt-2">Guarda una versión desde el editor con el botón 📷 Versión, o comparte el borrador para recibir comentarios.</p>
          </div>
          <div v-else class="space-y-3">
            <div v-for="item in historyItems" :key="item.id">
              <!-- Snapshot card -->
              <div
                v-if="item.type === 'snapshot'"
                class="bg-white dark:bg-stone-800 rounded-xl border border-amber-100 dark:border-stone-700 shadow-sm p-4 flex items-start gap-4"
              >
                <div class="w-8 h-8 rounded-full bg-amber-100 dark:bg-amber-900/30 flex items-center justify-center text-base shrink-0 mt-0.5">📷</div>
                <div class="flex-1 min-w-0">
                  <div class="flex items-center gap-2 flex-wrap">
                    <span class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ item.chapterTitle || 'Capítulo' }}</span>
                    <span v-if="item.label" class="text-xs px-2 py-0.5 bg-amber-50 dark:bg-amber-900/20 text-amber-700 dark:text-amber-400 rounded-full border border-amber-100 dark:border-amber-900/40">{{ item.label }}</span>
                  </div>
                  <div class="text-xs text-stone-400 dark:text-stone-500 mt-0.5">
                    {{ new Date(item.createdAt).toLocaleDateString('es', { day: 'numeric', month: 'long', year: 'numeric' }) }}
                    · {{ item.wordCount.toLocaleString() }} palabras
                  </div>
                  <div class="flex gap-3 mt-2">
                    <button @click="openCompare(item)" class="text-xs text-amber-600 dark:text-amber-500 hover:text-amber-800 dark:hover:text-amber-400 font-medium transition-colors">Comparar con versión actual</button>
                    <button @click="deleteSnapshot(item.id)" class="text-xs text-red-300 hover:text-red-500 transition-colors">Eliminar</button>
                  </div>
                </div>
              </div>
              <!-- Comment card -->
              <div
                v-else
                class="bg-white dark:bg-stone-800 rounded-xl border border-stone-100 dark:border-stone-700 shadow-sm p-4 flex items-start gap-4"
              >
                <div class="w-8 h-8 rounded-full bg-stone-100 dark:bg-stone-700 flex items-center justify-center text-base shrink-0 mt-0.5">💌</div>
                <div class="flex-1 min-w-0">
                  <div class="flex items-center gap-2 flex-wrap">
                    <span class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ item.reviewerName }}</span>
                    <span v-if="item.shareLabel" class="text-xs px-2 py-0.5 bg-stone-50 dark:bg-stone-700 text-stone-400 dark:text-stone-500 rounded-full border border-stone-100 dark:border-stone-600">{{ item.shareLabel }}</span>
                  </div>
                  <p class="text-sm text-stone-500 dark:text-stone-400 mt-1.5 leading-relaxed whitespace-pre-wrap">{{ item.content }}</p>
                  <div class="text-xs text-stone-400 dark:text-stone-500 mt-1">
                    {{ new Date(item.createdAt).toLocaleDateString('es', { day: 'numeric', month: 'long', year: 'numeric' }) }}
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- ── Audio tab ──────────────────────────────── -->
      <div v-else-if="tab === 'audio'" class="h-full overflow-y-auto p-6">
        <div class="max-w-3xl mx-auto">
          <div class="flex items-center justify-between mb-6">
            <h2 class="text-lg font-semibold text-stone-700 dark:text-stone-300">Notas de audio</h2>
            <div class="flex items-center gap-2">
              <!-- Record button -->
              <button
                v-if="!recording"
                @click="startRecording"
                class="flex items-center gap-2 bg-red-600 hover:bg-red-700 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
              >
                <span class="w-2 h-2 bg-white rounded-full shrink-0"></span>
                Grabar
              </button>
              <!-- Recording indicator -->
              <div v-else class="flex items-center gap-3">
                <span class="flex items-center gap-1.5 text-sm text-red-500 font-medium tabular-nums">
                  <span class="w-2 h-2 bg-red-500 rounded-full animate-pulse shrink-0"></span>
                  {{ recordingTime }}
                </span>
                <button
                  @click="stopRecording"
                  class="bg-stone-700 hover:bg-stone-600 dark:bg-stone-600 dark:hover:bg-stone-500 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
                >
                  Detener
                </button>
              </div>
              <!-- Upload button -->
              <label class="bg-amber-700 hover:bg-amber-800 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors cursor-pointer">
                {{ uploadingAudio ? 'Subiendo...' : '+ Subir' }}
                <input
                  type="file"
                  accept=".mp3,.wav,.ogg,.m4a,.webm,.aac"
                  class="hidden"
                  @change="onAudioUpload"
                />
              </label>
            </div>
          </div>
          <div v-if="audioNotes.length === 0" class="text-center py-16 text-stone-400 dark:text-stone-500">
            <div class="text-4xl mb-3">🎙️</div>
            <p>Graba o sube notas de voz, ideas habladas o bocetos de escenas.</p>
            <p class="text-sm mt-2">Formatos: MP3, WAV, OGG, M4A, WebM, AAC (máx. 100 MB)</p>
          </div>
          <div v-else class="space-y-3">
            <div
              v-for="a in audioNotes"
              :key="a.id"
              class="bg-white dark:bg-stone-800 rounded-xl border border-amber-100 dark:border-stone-700 shadow-sm p-4"
            >
              <div class="flex items-center justify-between mb-3">
                <h3 class="font-medium text-stone-700 dark:text-stone-200">{{ a.title }}</h3>
                <div class="flex items-center gap-3">
                  <span class="text-xs text-stone-400 dark:text-stone-500">{{ new Date(a.createdAt).toLocaleDateString('es') }}</span>
                  <button @click="deleteAudio(a.id)" class="text-xs text-red-300 hover:text-red-500 transition-colors">Eliminar</button>
                </div>
              </div>
              <audio
                controls
                :src="audioApi.fileUrl(a.id)"
                class="w-full h-10"
              />
              <p class="text-xs text-stone-400 dark:text-stone-500 mt-2">{{ a.originalFileName }}</p>
            </div>
          </div>
        </div>
      </div>

    </div>
  </div>

  <!-- Share menu backdrop -->
  <Teleport to="body">
    <div v-if="showShareMenu" class="fixed inset-0 z-40" @click="showShareMenu = false" />
  </Teleport>

  <!-- ── Note modal ─────────────────────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showNoteModal"
      class="fixed inset-0 bg-black/40 backdrop-blur-sm flex items-center justify-center z-50 p-4"
      @click.self="showNoteModal = false"
    >
      <div class="bg-white dark:bg-stone-800 rounded-2xl shadow-xl w-full max-w-lg p-6">
        <h2 class="text-lg font-semibold text-amber-900 dark:text-amber-400 mb-4">{{ editingNote ? 'Editar nota' : 'Nueva nota' }}</h2>
        <div class="space-y-3">
          <input
            v-model="noteForm.title"
            class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2.5 focus:outline-none focus:border-amber-500 text-sm"
            placeholder="Título"
          />
          <textarea
            v-model="noteForm.content"
            rows="8"
            class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2.5 focus:outline-none focus:border-amber-500 resize-none text-sm"
            style="font-family: Georgia, serif"
            placeholder="Escribe tu nota..."
          />
          <div class="flex gap-3">
            <button @click="saveNote" class="flex-1 bg-amber-700 hover:bg-amber-800 text-white font-medium py-2.5 rounded-lg transition-colors text-sm">Guardar</button>
            <button @click="showNoteModal = false" class="flex-1 bg-stone-100 dark:bg-stone-700 hover:bg-stone-200 dark:hover:bg-stone-600 text-stone-600 dark:text-stone-300 font-medium py-2.5 rounded-lg transition-colors text-sm">Cancelar</button>
          </div>
        </div>
      </div>
    </div>
  </Teleport>

  <!-- ── Character modal ────────────────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showCharModal"
      class="fixed inset-0 bg-black/40 backdrop-blur-sm flex items-center justify-center z-50 p-4"
      @click.self="showCharModal = false"
    >
      <div class="bg-white dark:bg-stone-800 rounded-2xl shadow-xl w-full max-w-lg p-6 max-h-[90vh] overflow-y-auto">
        <h2 class="text-lg font-semibold text-amber-900 dark:text-amber-400 mb-4">{{ editingChar ? 'Editar personaje' : 'Nuevo personaje' }}</h2>
        <div class="space-y-3">
          <!-- Image upload (only when editing) -->
          <div v-if="editingChar" class="flex items-center gap-4">
            <div class="w-16 h-16 rounded-full overflow-hidden bg-amber-100 dark:bg-stone-700 shrink-0 flex items-center justify-center">
              <img
                v-if="editingChar.imagePath"
                :src="charactersApi.imageUrl(editingChar.id) + '?t=' + editingChar.updatedAt"
                :alt="editingChar.name"
                class="w-full h-full object-cover"
              />
              <span v-else class="text-amber-700 dark:text-amber-400 font-bold text-2xl">{{ editingChar.name?.[0]?.toUpperCase() }}</span>
            </div>
            <label class="cursor-pointer text-sm text-amber-700 dark:text-amber-500 hover:text-amber-900 dark:hover:text-amber-400 font-medium transition-colors">
              {{ uploadingCharImage ? 'Subiendo...' : (editingChar.imagePath ? 'Cambiar imagen' : 'Agregar imagen') }}
              <input
                type="file"
                accept=".jpg,.jpeg,.png,.webp,.gif"
                class="hidden"
                :disabled="uploadingCharImage"
                @change="e => onCharImageUpload(e, editingChar.id)"
              />
            </label>
            <span class="text-xs text-stone-400 dark:text-stone-500">JPG, PNG, WebP · máx 10 MB</span>
          </div>
          <div class="grid grid-cols-2 gap-3">
            <div>
              <label class="block text-xs font-medium text-stone-500 dark:text-stone-400 mb-1">Nombre *</label>
              <input v-model="charForm.name" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500" placeholder="Nombre del personaje" />
            </div>
            <div>
              <label class="block text-xs font-medium text-stone-500 dark:text-stone-400 mb-1">Rol</label>
              <input v-model="charForm.role" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500" placeholder="Protagonista, antagonista..." />
            </div>
          </div>
          <div>
            <label class="block text-xs font-medium text-stone-500 dark:text-stone-400 mb-1">Descripción física</label>
            <textarea v-model="charForm.description" rows="2" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500 resize-none" placeholder="Cómo se ve el personaje..." />
          </div>
          <div>
            <label class="block text-xs font-medium text-stone-500 dark:text-stone-400 mb-1">Personalidad</label>
            <textarea v-model="charForm.personality" rows="2" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500 resize-none" placeholder="Rasgos de personalidad..." />
          </div>
          <div>
            <label class="block text-xs font-medium text-stone-500 dark:text-stone-400 mb-1">Historia / Backstory</label>
            <textarea v-model="charForm.backstory" rows="3" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500 resize-none" placeholder="De dónde viene, qué lo motiva..." />
          </div>
          <div class="flex gap-3 pt-2">
            <button @click="saveChar" :disabled="!charForm.name.trim()" class="flex-1 bg-amber-700 hover:bg-amber-800 disabled:opacity-50 text-white font-medium py-2.5 rounded-lg transition-colors text-sm">Guardar</button>
            <button @click="showCharModal = false" class="flex-1 bg-stone-100 dark:bg-stone-700 hover:bg-stone-200 dark:hover:bg-stone-600 text-stone-600 dark:text-stone-300 font-medium py-2.5 rounded-lg transition-colors text-sm">Cancelar</button>
          </div>
        </div>
      </div>
    </div>
  </Teleport>

  <!-- ── Review / Share modal ──────────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showReviewModal"
      class="fixed inset-0 bg-black/40 backdrop-blur-sm flex items-center justify-center z-50 p-4"
      @click.self="showReviewModal = false"
    >
      <div class="bg-white dark:bg-stone-800 rounded-2xl shadow-xl w-full max-w-lg p-6 max-h-[85vh] overflow-y-auto">
        <h2 class="text-lg font-semibold text-amber-900 dark:text-amber-400 mb-1">Enviar para revisión</h2>
        <p class="text-sm text-stone-400 dark:text-stone-500 mb-5">Genera un enlace que tus amigos o lectores pueden abrir para leer el borrador y dejarte notas.</p>

        <!-- Create new share -->
        <div class="bg-amber-50 dark:bg-stone-700 rounded-xl p-4 mb-6">
          <label class="block text-xs font-medium text-stone-500 dark:text-stone-400 mb-2">Etiqueta del enlace (para que recuerdes a quién lo enviaste)</label>
          <div class="flex gap-2">
            <input
              v-model="newShareLabel"
              class="flex-1 border border-amber-200 dark:border-stone-600 dark:bg-stone-600 dark:text-stone-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500"
              placeholder="Ej: Para Ana – primera revisión"
              @keydown.enter="createShare"
            />
            <button
              @click="createShare"
              :disabled="creatingShare || !newShareLabel.trim()"
              class="bg-amber-700 hover:bg-amber-800 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors whitespace-nowrap"
            >
              {{ creatingShare ? '...' : 'Crear enlace' }}
            </button>
          </div>
        </div>

        <!-- Existing shares -->
        <div v-if="shares.length === 0" class="text-center py-6 text-stone-400 dark:text-stone-500 text-sm">
          Aún no has creado ningún enlace de revisión.
        </div>
        <div v-else class="space-y-3">
          <div
            v-for="s in shares"
            :key="s.id"
            class="border border-stone-100 dark:border-stone-700 rounded-xl overflow-hidden"
          >
            <div class="p-4">
              <div class="flex items-start justify-between gap-3">
                <div class="flex-1 min-w-0">
                  <div class="font-medium text-stone-700 dark:text-stone-200 text-sm truncate">{{ s.label || 'Sin etiqueta' }}</div>
                  <div class="text-xs text-stone-400 dark:text-stone-500 mt-0.5">
                    {{ new Date(s.createdAt).toLocaleDateString('es', { day: 'numeric', month: 'long' }) }}
                    <span v-if="s.commentCount > 0" class="ml-2 text-amber-600 dark:text-amber-500 font-medium">
                      {{ s.commentCount }} {{ s.commentCount === 1 ? 'comentario' : 'comentarios' }}
                    </span>
                  </div>
                </div>
                <button
                  @click="deleteShare(s.id)"
                  class="text-xs text-red-300 hover:text-red-500 transition-colors shrink-0"
                >Eliminar</button>
              </div>

              <!-- URL visible + copy -->
              <div class="mt-3 flex items-center gap-2">
                <input
                  :value="reviewUrl(s.token)"
                  readonly
                  class="flex-1 text-xs text-stone-400 dark:text-stone-500 bg-stone-50 dark:bg-stone-900 border border-stone-100 dark:border-stone-700 rounded px-2 py-1.5 focus:outline-none select-all"
                  @click="($event.target as HTMLInputElement).select()"
                />
                <button
                  @click="copyReviewLink(s.token, s.id)"
                  class="text-xs font-medium px-2.5 py-1.5 rounded-lg border transition-colors shrink-0"
                  :class="copiedShareId === s.id
                    ? 'text-emerald-600 border-emerald-200 dark:border-emerald-800'
                    : 'text-amber-600 dark:text-amber-500 border-amber-200 dark:border-amber-800 hover:border-amber-400'"
                >{{ copiedShareId === s.id ? '✓ Copiado' : 'Copiar' }}</button>
              </div>

              <!-- Expand comments -->
              <button
                v-if="s.commentCount > 0"
                @click="toggleShareComments(s.id)"
                class="mt-2 text-xs text-stone-400 hover:text-stone-600 dark:hover:text-stone-300 transition-colors"
              >
                {{ expandedShareId === s.id ? '▲ Ocultar' : '▼ Ver comentarios' }}
              </button>
            </div>

            <!-- Comments list -->
            <div v-if="expandedShareId === s.id" class="border-t border-stone-100 dark:border-stone-700 bg-stone-50 dark:bg-stone-900/50 p-4 space-y-3">
              <div v-if="loadingComments === s.id" class="text-xs text-stone-400 text-center py-2">Cargando...</div>
              <div
                v-else
                v-for="c in shareComments[s.id]"
                :key="c.id"
                class="bg-white dark:bg-stone-800 rounded-lg p-3 border border-stone-100 dark:border-stone-700"
              >
                <div class="flex items-center justify-between mb-1.5">
                  <span class="text-sm font-medium text-stone-700 dark:text-stone-200">{{ c.reviewerName }}</span>
                  <span class="text-xs text-stone-400">{{ new Date(c.createdAt).toLocaleDateString('es') }}</span>
                </div>
                <p class="text-sm text-stone-600 dark:text-stone-300 leading-relaxed whitespace-pre-wrap">{{ c.content }}</p>
              </div>
            </div>
          </div>
        </div>

        <button @click="showReviewModal = false" class="mt-6 w-full bg-stone-100 dark:bg-stone-700 hover:bg-stone-200 dark:hover:bg-stone-600 text-stone-600 dark:text-stone-300 font-medium py-2.5 rounded-lg transition-colors text-sm">Cerrar</button>
      </div>
    </div>
  </Teleport>

  <!-- ── Compare modal ────────────────────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showCompareModal"
      class="fixed inset-0 bg-black/60 backdrop-blur-sm flex items-center justify-center z-50 p-4"
      @click.self="showCompareModal = false"
    >
      <div class="bg-white dark:bg-stone-800 rounded-2xl shadow-xl w-full max-w-5xl max-h-[90vh] flex flex-col">
        <div class="flex items-start justify-between p-6 border-b border-stone-100 dark:border-stone-700 shrink-0">
          <div>
            <h2 class="text-lg font-semibold text-amber-900 dark:text-amber-400">Comparar versiones</h2>
            <p v-if="compareSnapshot" class="text-sm text-stone-400 dark:text-stone-500 mt-0.5">
              {{ compareSnapshot.chapterTitle }} · {{ compareSnapshot.label || 'Sin etiqueta' }} ·
              {{ new Date(compareSnapshot.createdAt).toLocaleDateString('es', { day: 'numeric', month: 'long', year: 'numeric' }) }}
            </p>
          </div>
          <button @click="showCompareModal = false" class="text-stone-400 hover:text-stone-600 dark:hover:text-stone-300 text-xl leading-none transition-colors ml-4">✕</button>
        </div>
        <div v-if="loadingCompare" class="flex-1 flex items-center justify-center text-stone-400 dark:text-stone-500 py-16">
          Cargando...
        </div>
        <div v-else class="flex-1 overflow-hidden flex min-h-0">
          <div class="flex-1 flex flex-col overflow-hidden border-r border-stone-100 dark:border-stone-700">
            <div class="px-6 py-2.5 bg-stone-50 dark:bg-stone-900/50 border-b border-stone-100 dark:border-stone-700 shrink-0">
              <span class="text-xs font-semibold text-stone-400 uppercase tracking-wider">Versión guardada</span>
            </div>
            <textarea
              :value="compareSnapshot?.content ?? ''"
              readonly
              class="flex-1 resize-none p-6 text-sm text-stone-600 dark:text-stone-300 bg-transparent focus:outline-none leading-relaxed"
              style="font-family: Georgia, serif"
            />
          </div>
          <div class="flex-1 flex flex-col overflow-hidden">
            <div class="px-6 py-2.5 bg-amber-50 dark:bg-amber-900/10 border-b border-amber-100 dark:border-stone-700 shrink-0">
              <span class="text-xs font-semibold text-amber-600 dark:text-amber-500 uppercase tracking-wider">Versión actual</span>
            </div>
            <textarea
              :value="compareCurrentContent"
              readonly
              class="flex-1 resize-none p-6 text-sm text-stone-600 dark:text-stone-300 bg-transparent focus:outline-none leading-relaxed"
              style="font-family: Georgia, serif"
            />
          </div>
        </div>
      </div>
    </div>
  </Teleport>

  <!-- ── Story structure modal ─────────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showStructureModal"
      class="fixed inset-0 bg-black/40 backdrop-blur-sm flex items-center justify-center z-50 p-4"
      @click.self="showStructureModal = false"
    >
      <div class="bg-white dark:bg-stone-800 rounded-2xl shadow-xl w-full max-w-md p-6">
        <h2 class="text-lg font-semibold text-amber-900 dark:text-amber-400 mb-1">Usar una estructura</h2>
        <p class="text-sm text-stone-400 dark:text-stone-500 mb-5">Elige una plantilla y se crearán los capítulos con los nombres de cada etapa. Puedes renombrarlos después.</p>
        <div class="space-y-3">
          <button
            v-for="s in STRUCTURES"
            :key="s.key"
            @click="applyStructure(s)"
            :disabled="creatingStructure"
            class="w-full text-left border border-stone-200 dark:border-stone-600 rounded-xl p-4 hover:border-amber-400 dark:hover:border-amber-600 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors disabled:opacity-50"
          >
            <div class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ s.label }}</div>
            <div class="text-xs text-stone-400 dark:text-stone-500 mt-0.5 mb-2">{{ s.description }}</div>
            <div class="flex flex-wrap gap-1.5">
              <span
                v-for="(ch, i) in s.chapters"
                :key="i"
                class="text-xs bg-stone-100 dark:bg-stone-700 text-stone-500 dark:text-stone-400 px-2 py-0.5 rounded-full"
              >{{ ch }}</span>
            </div>
          </button>
        </div>
        <button @click="showStructureModal = false" class="mt-4 w-full bg-stone-100 dark:bg-stone-700 hover:bg-stone-200 dark:hover:bg-stone-600 text-stone-600 dark:text-stone-300 font-medium py-2.5 rounded-lg transition-colors text-sm">Cancelar</button>
      </div>
    </div>
  </Teleport>

  <!-- ── Reference modal ────────────────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showRefModal"
      class="fixed inset-0 bg-black/40 backdrop-blur-sm flex items-center justify-center z-50 p-4"
      @click.self="showRefModal = false"
    >
      <div class="bg-white dark:bg-stone-800 rounded-2xl shadow-xl w-full max-w-lg p-6">
        <h2 class="text-lg font-semibold text-amber-900 dark:text-amber-400 mb-4">{{ editingRef ? 'Editar referencia' : 'Nueva referencia' }}</h2>
        <div class="space-y-3">
          <input v-model="refForm.title" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2.5 text-sm focus:outline-none focus:border-amber-500" placeholder="Título *" />
          <div class="flex gap-2">
            <button
              @click="refForm.type = 'text'"
              class="flex-1 py-2 rounded-lg text-sm font-medium border transition-colors"
              :class="refForm.type === 'text' ? 'bg-amber-700 text-white border-amber-700' : 'bg-white dark:bg-stone-700 text-stone-500 dark:text-stone-400 border-stone-200 dark:border-stone-600 hover:border-amber-300'"
            >Texto</button>
            <button
              @click="refForm.type = 'url'"
              class="flex-1 py-2 rounded-lg text-sm font-medium border transition-colors"
              :class="refForm.type === 'url' ? 'bg-amber-700 text-white border-amber-700' : 'bg-white dark:bg-stone-700 text-stone-500 dark:text-stone-400 border-stone-200 dark:border-stone-600 hover:border-amber-300'"
            >Enlace</button>
          </div>
          <textarea
            v-if="refForm.type === 'text'"
            v-model="refForm.content"
            rows="5"
            class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2.5 text-sm focus:outline-none focus:border-amber-500 resize-none"
            style="font-family: Georgia, serif"
            placeholder="Cita, extracto, nota de investigación..."
          />
          <div v-else class="space-y-2">
            <input v-model="refForm.url" type="url" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2.5 text-sm focus:outline-none focus:border-amber-500" placeholder="https://..." />
            <textarea v-model="refForm.content" rows="3" class="w-full border border-stone-200 dark:border-stone-600 dark:bg-stone-700 dark:text-stone-200 rounded-lg px-3 py-2.5 text-sm focus:outline-none focus:border-amber-500 resize-none" placeholder="Notas sobre este enlace (opcional)" />
          </div>
          <div class="flex gap-3">
            <button @click="saveRef" :disabled="!refForm.title?.trim()" class="flex-1 bg-amber-700 hover:bg-amber-800 disabled:opacity-50 text-white font-medium py-2.5 rounded-lg transition-colors text-sm">Guardar</button>
            <button @click="showRefModal = false" class="flex-1 bg-stone-100 dark:bg-stone-700 hover:bg-stone-200 dark:hover:bg-stone-600 text-stone-600 dark:text-stone-300 font-medium py-2.5 rounded-lg transition-colors text-sm">Cancelar</button>
          </div>
        </div>
      </div>
    </div>
  </Teleport>

  <!-- ── Search modal ──────────────────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showSearch"
      class="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-start justify-center z-50 pt-20 px-4"
      @click.self="closeSearch"
    >
      <div class="bg-white dark:bg-stone-800 rounded-2xl shadow-2xl w-full max-w-xl overflow-hidden">
        <!-- Search input -->
        <div class="flex items-center gap-3 px-5 py-4 border-b border-stone-100 dark:border-stone-700">
          <svg class="w-5 h-5 text-stone-400 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z"/>
          </svg>
          <input
            v-model="searchQuery"
            @input="onSearchInput"
            class="flex-1 bg-transparent text-stone-800 dark:text-stone-100 placeholder:text-stone-400 focus:outline-none text-base"
            placeholder="Buscar capítulos, notas, personajes..."
            autofocus
            @keydown.escape="closeSearch"
          />
          <button @click="closeSearch" class="text-stone-400 hover:text-stone-600 dark:hover:text-stone-300 text-sm transition-colors">Esc</button>
        </div>

        <!-- Results -->
        <div class="max-h-96 overflow-y-auto">
          <div v-if="searchLoading" class="text-center py-8 text-stone-400 text-sm">Buscando...</div>

          <div v-else-if="searchQuery.trim().length >= 2 && searchResults">
            <template v-if="!searchResults.chapters.length && !searchResults.notes.length && !searchResults.characters.length && !searchResults.references.length">
              <div class="text-center py-8 text-stone-400 text-sm">Sin resultados para "{{ searchQuery }}"</div>
            </template>

            <!-- Chapters -->
            <div v-if="searchResults.chapters.length">
              <div class="px-5 py-2 text-xs font-semibold text-stone-400 uppercase tracking-wider bg-stone-50 dark:bg-stone-900/50">Capítulos</div>
              <button
                v-for="r in searchResults.chapters" :key="r.id"
                @click="goToChapterFromSearch(r.id)"
                class="w-full text-left px-5 py-3 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors border-b border-stone-50 dark:border-stone-700/50"
              >
                <div class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ r.title }}</div>
                <div v-if="r.excerpt" class="text-xs text-stone-400 dark:text-stone-500 mt-0.5 line-clamp-2">{{ r.excerpt }}</div>
              </button>
            </div>

            <!-- Notes -->
            <div v-if="searchResults.notes.length">
              <div class="px-5 py-2 text-xs font-semibold text-stone-400 uppercase tracking-wider bg-stone-50 dark:bg-stone-900/50">Notas</div>
              <button
                v-for="r in searchResults.notes" :key="r.id"
                @click="tab = 'notes'; closeSearch()"
                class="w-full text-left px-5 py-3 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors border-b border-stone-50 dark:border-stone-700/50"
              >
                <div class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ r.title }}</div>
                <div v-if="r.excerpt" class="text-xs text-stone-400 dark:text-stone-500 mt-0.5 line-clamp-2">{{ r.excerpt }}</div>
              </button>
            </div>

            <!-- Characters -->
            <div v-if="searchResults.characters.length">
              <div class="px-5 py-2 text-xs font-semibold text-stone-400 uppercase tracking-wider bg-stone-50 dark:bg-stone-900/50">Personajes</div>
              <button
                v-for="r in searchResults.characters" :key="r.id"
                @click="tab = 'characters'; closeSearch()"
                class="w-full text-left px-5 py-3 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors border-b border-stone-50 dark:border-stone-700/50"
              >
                <div class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ r.name }}</div>
                <div v-if="r.excerpt" class="text-xs text-stone-400 dark:text-stone-500 mt-0.5 line-clamp-2">{{ r.excerpt }}</div>
              </button>
            </div>

            <!-- References -->
            <div v-if="searchResults.references.length">
              <div class="px-5 py-2 text-xs font-semibold text-stone-400 uppercase tracking-wider bg-stone-50 dark:bg-stone-900/50">Referencias</div>
              <button
                v-for="r in searchResults.references" :key="r.id"
                @click="tab = 'references'; closeSearch()"
                class="w-full text-left px-5 py-3 hover:bg-amber-50 dark:hover:bg-stone-700 transition-colors"
              >
                <div class="font-medium text-stone-700 dark:text-stone-200 text-sm">{{ r.title }}</div>
                <div v-if="r.excerpt" class="text-xs text-stone-400 dark:text-stone-500 mt-0.5 line-clamp-2">{{ r.excerpt }}</div>
              </button>
            </div>
          </div>

          <div v-else-if="!searchQuery.trim()" class="px-5 py-6 text-xs text-stone-400 dark:text-stone-500 text-center">
            Escribe al menos 2 caracteres para buscar en capítulos, notas, personajes y referencias.
          </div>
        </div>
      </div>
    </div>
  </Teleport>

  <!-- ── Manuscript reading overlay ───────────────────────── -->
  <Teleport to="body">
    <div
      v-if="showManuscript"
      class="fixed inset-0 bg-stone-950/97 flex flex-col z-50"
      @keydown.escape.window="showManuscript = false"
    >
      <!-- Header -->
      <div class="flex items-center justify-between px-8 py-4 border-b border-stone-800 shrink-0">
        <div>
          <h2 class="text-lg font-semibold text-stone-100">{{ manuscriptData?.title }}</h2>
          <p v-if="manuscriptData?.genre" class="text-sm text-stone-500 mt-0.5">{{ manuscriptData.genre }}</p>
        </div>
        <div class="flex items-center gap-3">
          <button
            @click="downloadTxt()"
            class="text-sm text-stone-400 hover:text-stone-200 transition-colors flex items-center gap-1.5 border border-stone-700 hover:border-stone-500 px-3 py-1.5 rounded-lg"
          >
            <svg class="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-4l-4 4m0 0l-4-4m4 4V4"/>
            </svg>
            Descargar .txt
          </button>
          <button
            @click="showManuscript = false"
            class="text-stone-400 hover:text-stone-100 transition-colors border border-stone-700 hover:border-stone-500 px-3 py-1.5 rounded-lg text-sm"
          >✕ Cerrar</button>
        </div>
      </div>
      <!-- Body -->
      <div class="flex-1 overflow-y-auto">
        <div v-if="loadingManuscript" class="flex items-center justify-center h-full text-stone-500 text-sm">
          Cargando...
        </div>
        <div v-else-if="manuscriptData" class="max-w-2xl mx-auto px-8 py-14">
          <div
            v-for="ch in manuscriptData.chapters"
            :key="ch.id"
            class="mb-20"
          >
            <h3 class="text-base font-semibold text-stone-500 mb-8 pb-4 border-b border-stone-800 tracking-wide">
              {{ ch.order }}. {{ ch.title }}
              <span v-if="ch.wordCount" class="ml-3 text-xs text-stone-700 font-normal">{{ ch.wordCount.toLocaleString() }} pal.</span>
            </h3>
            <div
              class="text-stone-300 whitespace-pre-wrap"
              style="font-family: Georgia, 'Times New Roman', serif; font-size: 1.0625rem; line-height: 1.9;"
            >{{ ch.content || '' }}</div>
          </div>
          <div v-if="!manuscriptData.chapters?.length" class="text-center text-stone-600 py-16 text-sm">
            No hay capítulos con contenido todavía.
          </div>
        </div>
      </div>
    </div>
  </Teleport>

  <!-- ── Milestone celebration toast ───────────────────── -->
  <Teleport to="body">
    <Transition
      enter-active-class="transition-all duration-500 ease-out"
      enter-from-class="opacity-0 translate-y-4"
      enter-to-class="opacity-100 translate-y-0"
      leave-active-class="transition-all duration-500 ease-in"
      leave-from-class="opacity-100 translate-y-0"
      leave-to-class="opacity-0 translate-y-4"
    >
      <div
        v-if="celebration"
        class="fixed bottom-8 left-1/2 -translate-x-1/2 z-50 bg-amber-700 text-white px-7 py-4 rounded-2xl shadow-2xl text-center pointer-events-none"
      >
        <div class="text-2xl mb-1">🎉</div>
        <div class="font-bold text-base">{{ celebration.words.toLocaleString() }} palabras</div>
        <div class="text-sm opacity-80 mt-0.5">{{ celebration.message }}</div>
      </div>
    </Transition>
  </Teleport>
</template>
