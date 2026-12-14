import { AxiosError, AxiosHeaders, type AxiosResponse } from 'axios'
import type { PagedResult, Task } from '../types/task'

export const buildTask = (overrides: Partial<Task> = {}): Task => ({
  id: 'task-1',
  title: 'Revisar relatório',
  description: null,
  status: 'New',
  statusValue: 0,
  createdAt: '2026-05-14T19:00:00Z',
  updatedAt: null,
  createdByUsername: 'ana',
  canEdit: true,
  ...overrides,
})

export const buildPage = (items: Task[]): PagedResult<Task> => ({
  items,
  totalCount: items.length,
  page: 1,
  pageSize: 50,
  totalPages: 1,
  hasNextPage: false,
  hasPreviousPage: false,
})

export const buildResponse = <T>(data: T, status = 200): AxiosResponse<T> => ({
  data,
  status,
  statusText: '',
  headers: {},
  config: { headers: new AxiosHeaders() },
})

export const buildHttpError = (status: number, data: unknown = {}) =>
  new AxiosError('Request failed', undefined, undefined, undefined, buildResponse(data, status))
