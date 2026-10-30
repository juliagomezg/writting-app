<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useProjectsStore } from '../stores/projects'

const router = useRouter()
const store = useProjectsStore()

const showNew = ref(false)
const form = ref({ title: '', description: '', genre: '', wordGoal: '' })
const saving = ref(false)
const editingId = ref<string | null>(null)
const editForm = ref({ title: '', description: '', genre: '', wordGoal: '' })

onMounted(() => store.fetchAll())

async function createProject() {
  if (!form.value.title.trim()) return
  saving.value = true
  try {
    const project = await store.create({
      title: form.value.title,
      description: form.value.description || undefined,
      genre: form.value.genre || undefined,
      wordGoal: form.value.wordGoal ? parseInt(form.value.wordGoal) : undefined,
    })
    form.value = { title: '', description: '', genre: '', wordGoal: '' }
    showNew.value = false
    router.push(`/project/${project.id}`)
  } finally {
    saving.value = false
  }
}

function startEdit(p: { id: string; title: string; description?: string; genre?: string; wordGoal?: number }) {
  editingId.value = p.id
  editForm.value = {
    title: p.title,
    description: p.description ?? '',
    genre: p.genre ?? '',
    wordGoal: p.wordGoal ? String(p.wordGoal) : '',
  }
}

async function saveEdit() {
  if (!editingId.value) return
  await store.update(editingId.value, {
    title: editForm.value.title,
    description: editForm.value.description || undefined,
    genre: editForm.value.genre || undefined,
    wordGoal: editForm.value.wordGoal ? parseInt(editForm.value.wordGoal) : undefined,
  })
  editingId.value = null
}

async function deleteProject(id: string) {
  if (!confirm('¿Eliminar este proyecto y todo su contenido?')) return
  await store.remove(id)
}

const genres = ['Novela', 'Cuento', 'Poesía', 'Crónica', 'Ensayo', 'Guión', 'Otro']
</script>

<template>
  <div class="min-h-screen" style="background:#faf7f2">
    <!-- Header -->
    <header class="border-b border-amber-200 bg-white/70 backdrop-blur sticky top-0 z-10">
      <div class="max-w-5xl mx-auto px-6 py-4 flex items-center justify-between">
        <div class="flex items-center gap-3">
          <div class="w-8 h-8 bg-amber-700 rounded-md flex items-center justify-center">
            <svg class="w-5 h-5 text-white" fill="currentColor" viewBox="0 0 20 20">
              <path d="M9 4.804A7.968 7.968 0 005.5 4c-1.255 0-2.443.29-3.5.804v10A7.969 7.969 0 015.5 14c1.669 0 3.218.51 4.5 1.385A7.962 7.962 0 0114.5 14c1.255 0 2.443.29 3.5.804v-10A7.968 7.968 0 0014.5 4c-1.255 0-2.443.29-3.5.804V12a1 1 0 11-2 0V4.804z"/>
            </svg>
          </div>
          <span class="font-semibold text-amber-900 text-lg">Mi Taller de Escritura</span>
        </div>
        <button
          @click="showNew = true"
          class="bg-amber-700 hover:bg-amber-800 text-white text-sm font-medium px-4 py-2 rounded-lg transition-colors"
        >
          + Nuevo proyecto
        </button>
      </div>
    </header>

    <main class="max-w-5xl mx-auto px-6 py-10">
      <!-- Welcome banner (empty state) -->
      <div v-if="!store.loading && store.projects.length === 0" class="text-center py-20">
        <div class="text-6xl mb-4">✍️</div>
        <h2 class="text-2xl font-semibold text-amber-900 mb-2">Tu historia empieza aquí</h2>
        <p class="text-stone-500 mb-8">Crea tu primer proyecto y empieza a capturar ideas, personajes y tu escrito.</p>
        <button
          @click="showNew = true"
          class="bg-amber-700 hover:bg-amber-800 text-white font-medium px-6 py-3 rounded-lg transition-colors"
        >
          Crear mi primer proyecto
        </button>
      </div>

      <!-- Projects grid -->
      <div v-else>
        <h1 class="text-2xl font-semibold text-amber-900 mb-6">Mis proyectos</h1>
        <div v-if="store.loading" class="text-stone-400 py-10 text-center">Cargando...</div>
        <div v-else class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
          <div
            v-for="p in store.projects"
            :key="p.id"
            class="bg-white rounded-xl border border-amber-100 shadow-sm hover:shadow-md transition-shadow overflow-hidden"
          >
            <!-- Edit mode -->
            <div v-if="editingId === p.id" class="p-5 space-y-3">
              <input
                v-model="editForm.title"
                class="w-full border border-amber-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500"
                placeholder="Título"
              />
              <input
                v-model="editForm.genre"
                class="w-full border border-amber-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500"
                placeholder="Género"
              />
              <textarea
                v-model="editForm.description"
                rows="2"
                class="w-full border border-amber-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500 resize-none"
                placeholder="Descripción"
              />
              <input
                v-model="editForm.wordGoal"
                type="number"
                min="1"
                class="w-full border border-amber-200 rounded-lg px-3 py-2 text-sm focus:outline-none focus:border-amber-500"
                placeholder="Meta de palabras (ej: 50000)"
              />
              <div class="flex gap-2">
                <button @click="saveEdit" class="flex-1 bg-amber-700 text-white text-sm py-1.5 rounded-lg hover:bg-amber-800 transition-colors">Guardar</button>
                <button @click="editingId = null" class="flex-1 bg-stone-100 text-stone-600 text-sm py-1.5 rounded-lg hover:bg-stone-200 transition-colors">Cancelar</button>
              </div>
            </div>

            <!-- View mode -->
            <div v-else>
              <div
                class="p-5 cursor-pointer"
                @click="router.push(`/project/${p.id}`)"
              >
                <div v-if="p.genre" class="text-xs font-medium text-amber-600 bg-amber-50 border border-amber-200 px-2 py-0.5 rounded-full inline-block mb-2">
                  {{ p.genre }}
                </div>
                <h3 class="font-semibold text-stone-800 text-lg leading-tight mb-1">{{ p.title }}</h3>
                <p v-if="p.description" class="text-stone-500 text-sm line-clamp-2">{{ p.description }}</p>
                <div v-if="p.wordGoal" class="mt-3">
                  <div class="flex items-center justify-between text-xs text-stone-400 mb-1">
                    <span>Meta</span>
                    <span>{{ p.wordGoal.toLocaleString() }} palabras</span>
                  </div>
                </div>
                <p class="text-stone-400 text-xs mt-2">
                  Actualizado {{ new Date(p.updatedAt).toLocaleDateString('es', { day: 'numeric', month: 'long' }) }}
                </p>
              </div>
              <div class="border-t border-amber-50 px-5 py-2.5 flex gap-3">
                <button
                  @click="router.push(`/project/${p.id}`)"
                  class="text-xs text-amber-700 hover:text-amber-900 font-medium transition-colors"
                >
                  Abrir
                </button>
                <button
                  @click="startEdit(p)"
                  class="text-xs text-stone-400 hover:text-stone-600 transition-colors"
                >
                  Editar
                </button>
                <button
                  @click="deleteProject(p.id)"
                  class="text-xs text-red-300 hover:text-red-500 transition-colors ml-auto"
                >
                  Eliminar
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </main>

    <!-- New project modal -->
    <Teleport to="body">
      <div
        v-if="showNew"
        class="fixed inset-0 bg-black/40 backdrop-blur-sm flex items-center justify-center z-50 p-4"
        @click.self="showNew = false"
      >
        <div class="bg-white rounded-2xl shadow-xl w-full max-w-md p-6">
          <h2 class="text-xl font-semibold text-amber-900 mb-5">Nuevo proyecto</h2>
          <div class="space-y-4">
            <div>
              <label class="block text-sm font-medium text-stone-600 mb-1">Título *</label>
              <input
                v-model="form.title"
                class="w-full border border-stone-200 rounded-lg px-3 py-2.5 focus:outline-none focus:border-amber-500 transition-colors"
                placeholder="El título de tu escrito..."
                autofocus
                @keydown.enter="createProject"
              />
            </div>
            <div>
              <label class="block text-sm font-medium text-stone-600 mb-1">Género</label>
              <select
                v-model="form.genre"
                class="w-full border border-stone-200 rounded-lg px-3 py-2.5 focus:outline-none focus:border-amber-500 bg-white transition-colors"
              >
                <option value="">Seleccionar género...</option>
                <option v-for="g in genres" :key="g" :value="g">{{ g }}</option>
              </select>
            </div>
            <div>
              <label class="block text-sm font-medium text-stone-600 mb-1">Descripción</label>
              <textarea
                v-model="form.description"
                rows="3"
                class="w-full border border-stone-200 rounded-lg px-3 py-2.5 focus:outline-none focus:border-amber-500 resize-none transition-colors"
                placeholder="¿De qué trata tu historia?"
              />
            </div>
            <div>
              <label class="block text-sm font-medium text-stone-600 mb-1">Meta de palabras <span class="text-stone-400 font-normal">(opcional)</span></label>
              <input
                v-model="form.wordGoal"
                type="number"
                min="1"
                class="w-full border border-stone-200 rounded-lg px-3 py-2.5 focus:outline-none focus:border-amber-500 transition-colors"
                placeholder="Ej: 50000 para una novela corta"
              />
            </div>
            <div class="flex gap-3 pt-2">
              <button
                @click="createProject"
                :disabled="saving || !form.title.trim()"
                class="flex-1 bg-amber-700 hover:bg-amber-800 disabled:opacity-50 text-white font-medium py-2.5 rounded-lg transition-colors"
              >
                {{ saving ? 'Creando...' : 'Crear proyecto' }}
              </button>
              <button
                @click="showNew = false"
                class="flex-1 bg-stone-100 hover:bg-stone-200 text-stone-600 font-medium py-2.5 rounded-lg transition-colors"
              >
                Cancelar
              </button>
            </div>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>
