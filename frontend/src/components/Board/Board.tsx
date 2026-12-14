import { DragDropContext, type DropResult } from '@hello-pangea/dnd'
import toast from 'react-hot-toast'
import { TASK_STATUSES } from '../../constants/taskStatus'
import { useTasks } from '../../context/TaskContext'
import { getErrorMessage } from '../../utils/getErrorMessage'
import Column from './Column'

export default function Board() {
  const { tasks, updateTaskStatus } = useTasks()

  const handleDragEnd = async ({ destination, source, draggableId }: DropResult) => {
    if (!destination || destination.droppableId === source.droppableId) return

    const newStatus = TASK_STATUSES.find(({ value }) => String(value) === destination.droppableId)
    if (!newStatus) return

    try {
      await updateTaskStatus(draggableId, newStatus.value)
      toast.success(`Movido para ${newStatus.label}`)
    } catch (error) {
      toast.error(getErrorMessage(error, 'Erro ao mover tarefa'))
    }
  }

  return (
    <DragDropContext onDragEnd={handleDragEnd}>
      <div className="board">
        {TASK_STATUSES.map((status) => (
          <Column
            key={status.value}
            status={status.value}
            tasks={tasks.filter((task) => task.statusValue === status.value)}
          />
        ))}
      </div>
    </DragDropContext>
  )
}
