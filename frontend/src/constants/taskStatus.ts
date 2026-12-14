import type { TaskStatus } from '../types/task'

interface TaskStatusConfig {
  value: TaskStatus
  label: string
  icon: string
  modifier: string
}

export const TASK_STATUS: Record<TaskStatus, TaskStatusConfig> = {
  0: { value: 0, label: 'Novo', icon: '🔵', modifier: 'new' },
  1: { value: 1, label: 'Em Andamento', icon: '🟡', modifier: 'progress' },
  2: { value: 2, label: 'Finalizado', icon: '🟢', modifier: 'done' },
}

export const TASK_STATUSES = Object.values(TASK_STATUS)
