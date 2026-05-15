import { useState } from 'react'
import { useTasks } from '../context/TaskContext'
import Header from '../components/Layout/Header'
import Board from '../components/Board/Board'
import StatusFilter from '../components/Filters/StatusFilter'
import TaskModal from '../components/Modals/TaskModal'

export default function BoardPage() {
  const { loading, pagination, changePage } = useTasks()
  const [creating, setCreating] = useState(false)

  return (
    <div className="app-shell">
      <Header />

      <main className="main">
        <div className="toolbar">
          <button className="btn-primary" onClick={() => setCreating(true)}>
            ➕ Nova Tarefa
          </button>
          <StatusFilter />
        </div>

        {loading ? (
          <div className="spinner-wrap">
            <div className="spinner" />
          </div>
        ) : (
          <Board />
        )}

        {pagination.totalPages > 1 && (
          <div className="pagination">
            <button
              className="page-btn"
              disabled={pagination.page <= 1}
              onClick={() => changePage(pagination.page - 1)}
            >
              ← Anterior
            </button>

            {Array.from({ length: pagination.totalPages }, (_, i) => i + 1).map((p) => (
              <button
                key={p}
                className={`page-btn${pagination.page === p ? ' page-btn--active' : ''}`}
                onClick={() => changePage(p)}
              >
                {p}
              </button>
            ))}

            <button
              className="page-btn"
              disabled={pagination.page >= pagination.totalPages}
              onClick={() => changePage(pagination.page + 1)}
            >
              Próxima →
            </button>

            <span className="page-info">
              {pagination.totalCount} tarefa{pagination.totalCount !== 1 ? 's' : ''}
            </span>
          </div>
        )}
      </main>

      {creating && <TaskModal onClose={() => setCreating(false)} />}
    </div>
  )
}
