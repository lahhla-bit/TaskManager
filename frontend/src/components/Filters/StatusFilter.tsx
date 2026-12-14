import { useTasks } from '../../context/TaskContext'

const FILTERS = [
  { label: 'Todos', value: null },
  { label: '🔵 Novo', value: 0 },
  { label: '🟡 Em Andamento', value: 1 },
  { label: '🟢 Finalizado', value: 2 },
]

export default function StatusFilter() {
  const { statusFilter, changeStatusFilter } = useTasks()

  return (
    <div className="filter-group">
      {FILTERS.map((f) => (
        <button
          key={String(f.value)}
          className={`filter-chip${statusFilter === f.value ? ' filter-chip--active' : ''}`}
          onClick={() => changeStatusFilter(f.value)}
        >
          {f.label}
        </button>
      ))}
    </div>
  )
}
