import { DragDropContext } from '@hello-pangea/dnd'
import { useMemo } from 'react'
import toast from 'react-hot-toast'
import { useTasks } from '../../context/TaskContext'
import Column from './Column'

const DROPPABLE_TO_STATUS = {
  'col-0': 0,
  'col-1': 1,
  'col-2': 2,
}

export default function Board() {
  const { tasks, updateTaskStatus } = useTasks()

  const grouped = useMemo(() => ({
    0: tasks.filter((t) => t.statusValue === 0),
    1: tasks.filter((t) => t.statusValue === 1),
    2: tasks.filter((t) => t.statusValue === 2),
  }), [tasks])

  const handleDragEnd = async (result) => {
    const { destination, source, draggableId } = result
    if (!destination) return
    if (destination.droppableId === source.droppableId) return

    const newStatus = DROPPABLE_TO_STATUS[destination.droppableId]
    if (newStatus === undefined) return

    try {
      await updateTaskStatus(draggableId, newStatus)
      const labels = { 0: 'Novo', 1: 'Em Andamento', 2: 'Finalizado' }
      toast.success(`Movido para ${labels[newStatus]}`)
    } catch (err) {
      toast.error(err.response?.data?.error || 'Erro ao mover tarefa')
    }
  }

  return (
    <DragDropContext onDragEnd={handleDragEnd}>
      <div className="board">
        <Column statusValue={0} tasks={grouped[0]} />
        <Column statusValue={1} tasks={grouped[1]} />
        <Column statusValue={2} tasks={grouped[2]} />
      </div>
    </DragDropContext>
  )
}
