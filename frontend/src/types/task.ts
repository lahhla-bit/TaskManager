export type TaskStatus = 0 | 1 | 2

export interface Task {
  id: string
  title: string
  description: string | null
  status: string
  statusValue: TaskStatus
  createdAt: string
  updatedAt: string | null
  createdByUsername: string | null
  canEdit: boolean
}

export interface CreateTaskInput {
  title: string
  description: string | null
}

export interface UpdateTaskInput extends CreateTaskInput {
  status: TaskStatus
}

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
  hasNextPage: boolean
  hasPreviousPage: boolean
}
