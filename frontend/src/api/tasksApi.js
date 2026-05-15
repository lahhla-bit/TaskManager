import api from './axiosConfig'

export const tasksApi = {
  getAll: (page = 1, pageSize = 50, status = null) => {
    const params = { page, pageSize }
    if (status !== null && status !== undefined) params.status = status
    return api.get('/tasks', { params })
  },

  getById: (id) => api.get(`/tasks/${id}`),

  create: (data) => api.post('/tasks', data),

  update: (id, data) => api.put(`/tasks/${id}`, data),

  updateStatus: (id, status) => api.patch(`/tasks/${id}/status`, { status }),

  delete: (id) => api.delete(`/tasks/${id}`),
}
