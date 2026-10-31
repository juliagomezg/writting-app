import { defineStore } from 'pinia'
import { ref } from 'vue'
import { projectsApi } from '../services/api'

export interface Project {
  id: string
  title: string
  description?: string
  genre?: string
  wordGoal?: number
  color?: string
  createdAt: string
  updatedAt: string
}

export const useProjectsStore = defineStore('projects', () => {
  const projects = ref<Project[]>([])
  const loading = ref(false)

  async function fetchAll() {
    loading.value = true
    try {
      projects.value = await projectsApi.list()
    } finally {
      loading.value = false
    }
  }

  async function create(data: { title: string; description?: string; genre?: string; wordGoal?: number; color?: string }) {
    const project = await projectsApi.create(data)
    projects.value.unshift(project)
    return project
  }

  async function update(id: string, data: { title?: string; description?: string; genre?: string; wordGoal?: number; color?: string }) {
    const updated = await projectsApi.update(id, data)
    const idx = projects.value.findIndex(p => p.id === id)
    if (idx !== -1) projects.value[idx] = updated
    return updated
  }

  async function remove(id: string) {
    await projectsApi.delete(id)
    projects.value = projects.value.filter(p => p.id !== id)
  }

  return { projects, loading, fetchAll, create, update, remove }
})
