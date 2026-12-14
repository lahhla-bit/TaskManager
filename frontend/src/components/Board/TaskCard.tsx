import { Draggable } from '@hello-pangea/dnd'
import { useState } from 'react'
import { useTasks } from '../../context/TaskContext'
import TaskModal from '../Modals/TaskModal'
import ConfirmModal from '../Modals/ConfirmModal'

const STATUS_CLASS = { 0: 'new', 1: 'progress', 2: 'done' }
const STATUS_LABEL = { 0: 'Novo', 1: 'Em Andamento', 2: 'Finalizado' }

function formatDate(dateStr) {
  return new Date(dateStr).toLocaleDateString('pt-BR', {
    day: '2-digit', month: '2-digit', year: '2-digit',
  })
}

export default function TaskCard({ task, index }) {
  const { deleteTask } = useTasks()
  const [editing, setEditing] = useState(false)
  const [confirming, setConfirming] = useState(false)

  const statusKey = STATUS_CLASS[task.statusValue] ?? 'new'

  return (
    <>
      <Draggable draggableId={task.id} index={index} isDragDisabled={!task.canEdit}>
        {(provided, snapshot) => (
          <div
            ref={provided.innerRef}
            {...provided.draggableProps}
            {...provided.dragHandleProps}
            className={`card card--${statusKey}${snapshot.isDragging ? ' card--dragging' : ''}${task.canEdit ? '' : ' card--readonly'}`}
          >
            <p className="card__title">{task.title}</p>

            {task.description && (
              <p className="card__desc">{task.description}</p>
            )}

            <div className="card__footer">
              <span className={`badge badge--${statusKey}`}>
                {STATUS_LABEL[task.statusValue]}
              </span>

              {task.canEdit && (
                <div className="card__actions">
                  <button
                    className="btn-icon btn-icon--edit"
                    title="Editar"
                    onClick={(e) => { e.stopPropagation(); setEditing(true) }}
                  >
                    ✏️
                  </button>
                  <button
                    className="btn-icon btn-icon--delete"
                    title="Excluir"
                    onClick={(e) => { e.stopPropagation(); setConfirming(true) }}
                  >
                    🗑️
                  </button>
                </div>
              )}
            </div>

            <div style={{ marginTop: 6, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span className="card__date">📅 {formatDate(task.createdAt)}</span>
              {task.createdByUsername && (
                <span className="card__author" title={`Criado por ${task.createdByUsername}`}>
                  👤 {task.createdByUsername}
                </span>
              )}
            </div>
          </div>
        )}
      </Draggable>

      {editing && (
        <TaskModal task={task} onClose={() => setEditing(false)} />
      )}

      {confirming && (
        <ConfirmModal
          title="Excluir tarefa"
          message={`Tem certeza que deseja excluir "${task.title}"? Esta ação não pode ser desfeita.`}
          onConfirm={() => deleteTask(task.id)}
          onClose={() => setConfirming(false)}
        />
      )}
    </>
  )
}
