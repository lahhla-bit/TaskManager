import { TASK_STATUSES } from '../../constants/taskStatus'
import { useTasks } from '../../context/TaskContext'

const FILTERS = [
  { label: 'Todos', value: null },
  ...TASK_STATUSES.map(({ icon, label, value }) => ({ label: `${icon} ${label}`, value })),
]

export default function StatusFilter() {
  const { statusFilter, changeStatusFilter } = useTasks()

  return (
    <div className="filter-group">
      {FILTERS.map(({ label, value }) => (
        <button
          key={label}
          className={`filter-chip${statusFilter === value ? ' filter-chip--active' : ''}`}
          onClick={() => changeStatusFilter(value)}
        >
          {label}
        </button>
      ))}
    </div>
  )
}
