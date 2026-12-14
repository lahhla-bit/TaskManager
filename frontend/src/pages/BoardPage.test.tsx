import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Toaster } from 'react-hot-toast'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { tasksApi } from '../api/tasksApi'
import { AuthProvider } from '../context/AuthContext'
import { TaskProvider } from '../context/TaskContext'
import { buildHttpError, buildPage, buildResponse, buildTask } from '../test/factories'
import type { Task } from '../types/task'
import BoardPage from './BoardPage'

const renderBoard = async (tasks: Task[]) => {
  vi.spyOn(tasksApi, 'getAll').mockResolvedValue(buildResponse(buildPage(tasks)))
  render(
    <MemoryRouter>
      <AuthProvider>
        <TaskProvider>
          <BoardPage />
        </TaskProvider>
      </AuthProvider>
      <Toaster />
    </MemoryRouter>,
  )
  await waitFor(() => expect(document.querySelector('.board')).toBeInTheDocument())
}

describe('BoardPage', () => {
  beforeEach(() => localStorage.setItem('token', 'token-1'))

  it('só oferece edição e exclusão nas tarefas que o usuário pode alterar', async () => {
    await renderBoard([
      buildTask({ id: '1', title: 'Minha' }),
      buildTask({ id: '2', title: 'De outro', canEdit: false }),
    ])

    expect(screen.getByText('De outro')).toBeInTheDocument()
    expect(screen.getAllByTitle('Editar')).toHaveLength(1)
    expect(screen.getAllByTitle('Excluir')).toHaveLength(1)
  })

  it('cria uma tarefa e a exibe no board', async () => {
    await renderBoard([])
    const create = vi
      .spyOn(tasksApi, 'create')
      .mockResolvedValue(buildResponse(buildTask({ title: 'Nova' })))

    await userEvent.click(screen.getByRole('button', { name: /Nova Tarefa/ }))
    await userEvent.type(screen.getByLabelText('Título *'), '  Nova  ')
    await userEvent.click(screen.getByRole('button', { name: /Criar/ }))

    expect(await screen.findByText('Nova')).toBeInTheDocument()
    expect(create).toHaveBeenCalledWith({ title: 'Nova', description: null })
  })

  it('exige título para salvar', async () => {
    await renderBoard([])
    const create = vi.spyOn(tasksApi, 'create')

    await userEvent.click(screen.getByRole('button', { name: /Nova Tarefa/ }))
    await userEvent.click(screen.getByRole('button', { name: /Criar/ }))

    expect(screen.getByText('Título é obrigatório')).toBeInTheDocument()
    expect(create).not.toHaveBeenCalled()
  })

  it('exclui a tarefa após a confirmação', async () => {
    await renderBoard([buildTask()])
    const remove = vi.spyOn(tasksApi, 'delete').mockResolvedValue(buildResponse(undefined, 204))

    await userEvent.click(screen.getByTitle('Excluir'))
    await userEvent.click(screen.getByRole('button', { name: 'Excluir', description: '' }))

    await waitFor(() => expect(screen.queryByText('Revisar relatório')).not.toBeInTheDocument())
    expect(remove).toHaveBeenCalledWith('task-1')
  })

  it('mantém a tarefa e avisa quando a exclusão falha', async () => {
    await renderBoard([buildTask()])
    vi.spyOn(tasksApi, 'delete').mockRejectedValue(buildHttpError(403, { error: 'Sem permissão' }))

    await userEvent.click(screen.getByTitle('Excluir'))
    await userEvent.click(screen.getByRole('button', { name: 'Excluir', description: '' }))

    expect(await screen.findByText('Sem permissão')).toBeInTheDocument()
    expect(screen.getByText('Revisar relatório')).toBeInTheDocument()
  })

  it('recarrega a lista ao filtrar por status', async () => {
    await renderBoard([buildTask()])

    await userEvent.click(screen.getByRole('button', { name: /Finalizado/ }))

    expect(tasksApi.getAll).toHaveBeenLastCalledWith(1, 50, 2)
  })
})
