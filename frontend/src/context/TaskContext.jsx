import { createContext, useContext, useState, useCallback, useEffect } from 'react'
import toast from 'react-hot-toast'
import { tasksApi } from '../api/tasksApi'
import { useAuth } from './AuthContext'

const TaskContext = createContext(null)

const PAGE_SIZE = 50

export function TaskProvider({ children }) {
  const { isAuthenticated } = useAuth()
  const [tasks, setTasks] = useState([])
  const [loading, setLoading] = useState(false)
  const [statusFilter, setStatusFilter] = useState(null)
  const [pagination, setPagination] = useState({ page: 1, totalPages: 1, totalCount: 0 })

  const fetchTasks = useCallback(async (page = 1, status = statusFilter) => {
    if (!isAuthenticated) return
    setLoading(true)
    try {
      const { data } = await tasksApi.getAll(page, PAGE_SIZE, status)
      setTasks(data.items)
      setPagination({ page: data.page, totalPages: data.totalPages, totalCount: data.totalCount })
    } catch {
      toast.error('Erro ao carregar tarefas')
    } finally {
      setLoading(false)
    }
  }, [isAuthenticated, statusFilter])

  useEffect(() => { fetchTasks(1, statusFilter) }, [isAuthenticated, statusFilter])

  const createTask = useCallback(async (data) => {
    const { data: created } = await tasksApi.create(data)
    setTasks((prev) => [created, ...prev])
    toast.success('Tarefa criada!')
    return created
  }, [])

  const updateTask = useCallback(async (id, data) => {
    const { data: updated } = await tasksApi.update(id, data)
    setTasks((prev) => prev.map((t) => (t.id === id ? updated : t)))
    toast.success('Tarefa atualizada!')
    return updated
  }, [])

  const updateTaskStatus = useCallback(async (id, status) => {
    const { data: updated } = await tasksApi.updateStatus(id, status)
    setTasks((prev) => prev.map((t) => (t.id === id ? updated : t)))
    return updated
  }, [])

  const deleteTask = useCallback(async (id) => {
    await tasksApi.delete(id)
    setTasks((prev) => prev.filter((t) => t.id !== id))
    toast.success('Tarefa excluída')
  }, [])

  const changeStatusFilter = useCallback((status) => {
    setStatusFilter(status)
  }, [])

  const changePage = useCallback((page) => {
    fetchTasks(page, statusFilter)
  }, [fetchTasks, statusFilter])

  return (
    <TaskContext.Provider value={{
      tasks,
      loading,
      statusFilter,
      pagination,
      fetchTasks,
      createTask,
      updateTask,
      updateTaskStatus,
      deleteTask,
      changeStatusFilter,
      changePage,
    }}>
      {children}
    </TaskContext.Provider>
  )
}

export const useTasks = () => {
  const ctx = useContext(TaskContext)
  if (!ctx) throw new Error('useTasks must be used within TaskProvider')
  return ctx
}
