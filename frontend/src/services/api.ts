import axios from 'axios'

const http = axios.create({ baseURL: '/api' })

export const projectsApi = {
  list: () => http.get('/projects').then(r => r.data),
  get: (id: string) => http.get(`/projects/${id}`).then(r => r.data),
  create: (data: { title: string; description?: string; genre?: string; wordGoal?: number; color?: string }) =>
    http.post('/projects', data).then(r => r.data),
  update: (id: string, data: { title?: string; description?: string; genre?: string; wordGoal?: number; color?: string }) =>
    http.put(`/projects/${id}`, data).then(r => r.data),
  delete: (id: string) => http.delete(`/projects/${id}`),
  stats: (id: string) => http.get(`/projects/${id}/stats`).then(r => r.data),
  manuscript: (id: string) => http.get(`/projects/${id}/manuscript`).then(r => r.data),
  exportTxtUrl: (id: string) => `/api/projects/${id}/export/txt`,
  exportMdUrl: (id: string) => `/api/projects/${id}/export/md`,
}

export const notesApi = {
  list: (projectId: string) => http.get(`/projects/${projectId}/notes`).then(r => r.data),
  create: (projectId: string, data: { title?: string; content?: string }) =>
    http.post(`/projects/${projectId}/notes`, data).then(r => r.data),
  update: (id: string, data: { title?: string; content?: string }) =>
    http.put(`/notes/${id}`, data).then(r => r.data),
  delete: (id: string) => http.delete(`/notes/${id}`),
}

export const charactersApi = {
  list: (projectId: string) => http.get(`/projects/${projectId}/characters`).then(r => r.data),
  create: (projectId: string, data: CharacterPayload) =>
    http.post(`/projects/${projectId}/characters`, data).then(r => r.data),
  update: (id: string, data: CharacterPayload) =>
    http.put(`/characters/${id}`, data).then(r => r.data),
  delete: (id: string) => http.delete(`/characters/${id}`),
  uploadImage: (id: string, file: File) => {
    const form = new FormData()
    form.append('file', file)
    return http.post(`/characters/${id}/image`, form).then(r => r.data)
  },
  imageUrl: (id: string) => `/api/characters/${id}/image`,
}

export const referencesApi = {
  list: (projectId: string) => http.get(`/projects/${projectId}/references`).then(r => r.data),
  create: (projectId: string, data: ReferencePayload) =>
    http.post(`/projects/${projectId}/references`, data).then(r => r.data),
  update: (id: string, data: ReferencePayload) =>
    http.put(`/references/${id}`, data).then(r => r.data),
  delete: (id: string) => http.delete(`/references/${id}`),
}

export const chaptersApi = {
  list: (projectId: string) => http.get(`/projects/${projectId}/chapters`).then(r => r.data),
  get: (id: string) => http.get(`/chapters/${id}`).then(r => r.data),
  create: (projectId: string, data: { title?: string; content?: string }) =>
    http.post(`/projects/${projectId}/chapters`, data).then(r => r.data),
  update: (id: string, data: { title?: string; content?: string; synopsis?: string }) =>
    http.put(`/chapters/${id}`, data).then(r => r.data),
  delete: (id: string) => http.delete(`/chapters/${id}`),
  reorder: (projectId: string, ids: string[]) =>
    http.post(`/projects/${projectId}/chapters/reorder`, { ids }),
}

export const searchApi = {
  search: (projectId: string, q: string) =>
    http.get(`/projects/${projectId}/search`, { params: { q } }).then(r => r.data),
}

export const audioApi = {
  list: (projectId: string) => http.get(`/projects/${projectId}/audio`).then(r => r.data),
  upload: (projectId: string, file: File, title?: string) => {
    const form = new FormData()
    form.append('file', file)
    if (title) form.append('title', title)
    return http.post(`/projects/${projectId}/audio`, form).then(r => r.data)
  },
  fileUrl: (id: string) => `/api/audio/${id}/file`,
  delete: (id: string) => http.delete(`/audio/${id}`),
}

export const sharesApi = {
  list: (projectId: string) => http.get(`/projects/${projectId}/shares`).then(r => r.data),
  create: (projectId: string, label: string) =>
    http.post(`/projects/${projectId}/shares`, { label }).then(r => r.data),
  delete: (shareId: string) => http.delete(`/shares/${shareId}`),
  comments: (shareId: string) => http.get(`/shares/${shareId}/comments`).then(r => r.data),
  projectComments: (projectId: string) => http.get(`/projects/${projectId}/comments`).then(r => r.data),
}

export const snapshotsApi = {
  list: (projectId: string) => http.get(`/projects/${projectId}/snapshots`).then(r => r.data),
  get: (id: string) => http.get(`/snapshots/${id}`).then(r => r.data),
  create: (chapterId: string, label: string) =>
    http.post(`/chapters/${chapterId}/snapshots`, { label }).then(r => r.data),
  delete: (id: string) => http.delete(`/snapshots/${id}`),
}

export const reviewApi = {
  getDraft: (token: string) => http.get(`/review/${token}`).then(r => r.data),
  addComment: (token: string, reviewerName: string, content: string) =>
    http.post(`/review/${token}/comments`, { reviewerName, content }).then(r => r.data),
}

export interface CharacterPayload {
  name?: string
  role?: string
  description?: string
  personality?: string
  backstory?: string
}

export interface ReferencePayload {
  title?: string
  content?: string
  url?: string
  type?: 'text' | 'url'
}
