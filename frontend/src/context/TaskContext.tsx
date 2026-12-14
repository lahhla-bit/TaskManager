import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import toast from 'react-hot-toast'
import { tasksApi } from '../api/tasksApi'
import type { CreateTaskInput, Task, TaskStatus, UpdateTaskInput } from '../types/task'
import { getErrorMessage } from '../utils/getErrorMessage'

interface Pagination {
  page: number
  totalPages: number
  totalCount: number
}

interface TaskContextValue {
  tasks: Task[]
  loading: boolean
  statusFilter: TaskStatus | null
  pagination: Pagination
  createTask: (data: CreateTaskInput) => Promise<void>
  updateTask: (id: string, data: UpdateTaskInput) => Promise<void>
  updateTaskStatus: (id: string, status: TaskStatus) => Promise<void>
  deleteTask: (id: string) => Promise<void>
  changeStatusFilter: (status: TaskStatus | null) => void
  changePage: (page: number) => void
}

const TaskContext = createContext<TaskContextValue | null>(null)

const PAGE_SIZE = 50

const replaceTask = (updated: Task) => (tasks: Task[]) =>
  tasks.map((task) => (task.id === updated.id ? updated : task))

export function TaskProvider({ children }: { children: ReactNode }) {
  const [tasks, setTasks] = useState<Task[]>([])
  const [loading, setLoading] = useState(true)
  const [query, setQuery] = useState<{ page: number; status: TaskStatus | null }>({ page: 1, status: null })
  const [pagination, setPagination] = useState<Pagination>({ page: 1, totalPages: 1, totalCount: 0 })

  useEffect(() => {
    let ignore = false

    tasksApi
      .getAll(query.page, PAGE_SIZE, query.status)
      .then(({ data }) => {
        if (ignore) return
        setTasks(data.items)
        setPagination({ page: data.page, totalPages: data.totalPages, totalCount: data.totalCount })
      })
      .catch((error: unknown) => {
        if (!ignore) toast.error(getErrorMessage(error, 'Erro ao carregar tarefas'))
      })
      .finally(() => {
        if (!ignore) setLoading(false)
      })

    return () => {
      ignore = true
    }
  }, [query])

  const changeStatusFilter = useCallback((status: TaskStatus | null) => {
    setLoading(true)
    setQuery({ page: 1, status })
  }, [])

  const changePage = useCallback((page: number) => {
    setLoading(true)
    setQuery((current) => ({ ...current, page }))
  }, [])

  const createTask = useCallback(async (input: CreateTaskInput) => {
    const { data: created } = await tasksApi.create(input)
    setTasks((current) => [created, ...current])
    toast.success('Tarefa criada!')
  }, [])

  const updateTask = useCallback(async (id: string, input: UpdateTaskInput) => {
    const { data: updated } = await tasksApi.update(id, input)
    setTasks(replaceTask(updated))
    toast.success('Tarefa atualizada!')
  }, [])

  const updateTaskStatus = useCallback(async (id: string, status: TaskStatus) => {
    const { data: updated } = await tasksApi.updateStatus(id, status)
    setTasks(replaceTask(updated))
  }, [])

  const deleteTask = useCallback(async (id: string) => {
    await tasksApi.delete(id)
    setTasks((current) => current.filter((task) => task.id !== id))
    toast.success('Tarefa excluída')
  }, [])

  return (
    <TaskContext.Provider
      value={{
        tasks,
        loading,
        statusFilter: query.status,
        pagination,
        createTask,
        updateTask,
        updateTaskStatus,
        deleteTask,
        changeStatusFilter,
        changePage,
      }}
    >
      {children}
    </TaskContext.Provider>
  )
}

export function useTasks() {
  const context = useContext(TaskContext)
  if (!context) throw new Error('useTasks must be used within TaskProvider')
  return context
}
