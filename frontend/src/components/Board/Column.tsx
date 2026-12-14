import { Droppable } from '@hello-pangea/dnd'
import { TASK_STATUS } from '../../constants/taskStatus'
import type { Task, TaskStatus } from '../../types/task'
import TaskCard from './TaskCard'

interface ColumnProps {
  status: TaskStatus
  tasks: Task[]
}

export default function Column({ status, tasks }: ColumnProps) {
  const { label, modifier } = TASK_STATUS[status]

  return (
    <div className="column">
      <div className="column__header">
        <span className="column__title">
          <span className={`column__dot column__dot--${modifier}`} />
          {label}
        </span>
        <span className="column__count">{tasks.length}</span>
      </div>

      <Droppable droppableId={String(status)}>
        {(provided, snapshot) => (
          <div
            ref={provided.innerRef}
            {...provided.droppableProps}
            className={`column__body${snapshot.isDraggingOver ? ' column__body--dragging-over' : ''}`}
          >
            {tasks.length === 0 && !snapshot.isDraggingOver && (
              <div className="column__empty">Sem tarefas aqui</div>
            )}

            {tasks.map((task, index) => (
              <TaskCard key={task.id} task={task} index={index} />
            ))}

            {provided.placeholder}
          </div>
        )}
      </Droppable>
    </div>
  )
}
