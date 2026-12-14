import { Droppable } from '@hello-pangea/dnd'
import TaskCard from './TaskCard'

const COLUMN_CONFIG = {
  0: { title: 'Novo',          dotClass: 'column__dot--new',      droppableId: 'col-0' },
  1: { title: 'Em Andamento',  dotClass: 'column__dot--progress', droppableId: 'col-1' },
  2: { title: 'Finalizado',    dotClass: 'column__dot--done',     droppableId: 'col-2' },
}

export default function Column({ statusValue, tasks }) {
  const config = COLUMN_CONFIG[statusValue]

  return (
    <div className="column">
      <div className="column__header">
        <span className="column__title">
          <span className={`column__dot ${config.dotClass}`} />
          {config.title}
        </span>
        <span className="column__count">{tasks.length}</span>
      </div>

      <Droppable droppableId={config.droppableId}>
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
