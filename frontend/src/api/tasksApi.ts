import type { CreateTaskInput, PagedResult, Task, TaskStatus, UpdateTaskInput } from '../types/task'
import api from './axiosConfig'

export const tasksApi = {
  getAll: (page: number, pageSize: number, status: TaskStatus | null) =>
    api.get<PagedResult<Task>>('/tasks', { params: { page, pageSize, status } }),

  create: (data: CreateTaskInput) => api.post<Task>('/tasks', data),

  update: (id: string, data: UpdateTaskInput) => api.put<Task>(`/tasks/${id}`, data),

  updateStatus: (id: string, status: TaskStatus) => api.patch<Task>(`/tasks/${id}/status`, { status }),

  delete: (id: string) => api.delete<void>(`/tasks/${id}`),
}
