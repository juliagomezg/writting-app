<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { reviewApi } from '../services/api'

const route = useRoute()
const token = route.params.token as string

type Draft = {
  projectTitle: string
  genre?: string
  label: string
  createdAt: string
  chapters: { order: number; title: string; content: string; wordCount: number }[]
}

const draft = ref<Draft | null>(null)
const notFound = ref(false)
const loading = ref(true)

const reviewerName = ref('')
const commentContent = ref('')
const submitting = ref(false)
const submitted = ref(false)
const submitError = ref('')

onMounted(async () => {
  try {
    draft.value = await reviewApi.getDraft(token)
  } catch {
    notFound.value = true
  } finally {
    loading.value = false
  }
})

async function submitComment() {
  if (!reviewerName.value.trim() || !commentContent.value.trim()) return
  submitting.value = true
  submitError.value = ''
  try {
    await reviewApi.addComment(token, reviewerName.value, commentContent.value)
    submitted.value = true
  } catch (e: any) {
    submitError.value = e?.response?.data?.error ?? 'Ocurrió un error. Intenta de nuevo.'
  } finally {
    submitting.value = false
  }
}

function totalWords(chapters: Draft['chapters']) {
  return chapters.reduce((sum, c) => sum + c.wordCount, 0)
}
</script>

<template>
  <div class="min-h-screen bg-stone-50" style="font-family: Georgia, 'Times New Roman', serif">

    <!-- Loading -->
    <div v-if="loading" class="flex items-center justify-center min-h-screen text-stone-400">
      <div class="text-center">
        <div class="text-3xl mb-3">📖</div>
        <p class="text-sm">Cargando borrador...</p>
      </div>
    </div>

    <!-- Not found -->
    <div v-else-if="notFound" class="flex items-center justify-center min-h-screen text-stone-500">
      <div class="text-center max-w-sm px-6">
        <div class="text-4xl mb-4">🔒</div>
        <h2 class="text-xl font-semibold text-stone-700 mb-2">Borrador no disponible</h2>
        <p class="text-sm leading-relaxed">Este enlace ya no está activo o no existe. Pide al escritor que te envíe uno nuevo.</p>
      </div>
    </div>

    <!-- Draft content -->
    <div v-else-if="draft" class="max-w-2xl mx-auto px-6 py-12">

      <!-- Header -->
      <div class="mb-10">
        <div class="flex items-center gap-2 text-xs text-amber-600 font-medium uppercase tracking-wider mb-4">
          <span class="w-4 h-px bg-amber-400 inline-block"></span>
          Borrador para revisión
          <span class="w-4 h-px bg-amber-400 inline-block"></span>
        </div>
        <h1 class="text-3xl font-bold text-stone-900 leading-tight mb-2">{{ draft.projectTitle }}</h1>
        <div class="flex items-center gap-3 text-sm text-stone-400">
          <span v-if="draft.genre" class="text-amber-600">{{ draft.genre }}</span>
          <span v-if="draft.genre">·</span>
          <span>{{ totalWords(draft.chapters).toLocaleString() }} palabras</span>
          <span>·</span>
          <span>{{ draft.chapters.length }} {{ draft.chapters.length === 1 ? 'capítulo' : 'capítulos' }}</span>
        </div>
        <div v-if="draft.label" class="mt-3 text-sm text-stone-500 italic">"{{ draft.label }}"</div>
      </div>

      <hr class="border-amber-200 mb-10" />

      <!-- Chapters -->
      <div class="space-y-12">
        <div v-for="ch in draft.chapters" :key="ch.order">
          <h2 class="text-lg font-semibold text-stone-700 mb-1">{{ ch.title }}</h2>
          <div class="text-xs text-stone-400 mb-5">{{ ch.wordCount.toLocaleString() }} palabras</div>
          <div
            class="text-stone-700 leading-relaxed whitespace-pre-wrap"
            style="font-size: 1.05rem; line-height: 1.85"
          >{{ ch.content }}</div>
        </div>
      </div>

      <hr class="border-amber-200 mt-14 mb-10" />

      <!-- Comment form / Success -->
      <div class="pb-16">
        <div v-if="!submitted">
          <h3 class="text-lg font-semibold text-stone-800 mb-1">Deja tus comentarios</h3>
          <p class="text-sm text-stone-400 mb-6">El autor recibirá tus notas directamente en su proyecto.</p>
          <div class="space-y-4">
            <div>
              <label class="block text-sm font-medium text-stone-600 mb-1">Tu nombre *</label>
              <input
                v-model="reviewerName"
                class="w-full border border-stone-200 rounded-lg px-3 py-2.5 text-sm text-stone-800 placeholder:text-stone-400 focus:outline-none focus:border-amber-500 transition-colors bg-white"
                placeholder="¿Cómo te llamas?"
                maxlength="100"
              />
            </div>
            <div>
              <label class="block text-sm font-medium text-stone-600 mb-1">Comentarios *</label>
              <textarea
                v-model="commentContent"
                rows="7"
                class="w-full border border-stone-200 rounded-lg px-3 py-2.5 text-sm text-stone-800 placeholder:text-stone-400 focus:outline-none focus:border-amber-500 resize-none transition-colors bg-white"
                style="font-family: Georgia, serif"
                placeholder="¿Qué te pareció? ¿Algo que confundió, emocionó, o te gustaría ver más? Cualquier observación ayuda al escritor."
                maxlength="3000"
              />
              <div class="text-right text-xs text-stone-300 mt-1">{{ commentContent.length }}/3000</div>
            </div>
            <p v-if="submitError" class="text-sm text-red-500">{{ submitError }}</p>
            <button
              @click="submitComment"
              :disabled="submitting || !reviewerName.trim() || !commentContent.trim()"
              class="w-full bg-amber-700 hover:bg-amber-800 disabled:opacity-50 text-white font-medium py-3 rounded-lg transition-colors"
            >
              {{ submitting ? 'Enviando...' : 'Enviar comentarios' }}
            </button>
          </div>
        </div>

        <!-- Success -->
        <div v-else class="text-center py-8">
          <div class="text-4xl mb-4">💌</div>
          <h3 class="text-xl font-semibold text-stone-800 mb-2">¡Gracias, {{ reviewerName }}!</h3>
          <p class="text-stone-500 text-sm leading-relaxed max-w-sm mx-auto">
            Tus comentarios fueron enviados. El autor los recibirá en su proyecto y los tendrá en cuenta.
          </p>
        </div>
      </div>

    </div>
  </div>
</template>
