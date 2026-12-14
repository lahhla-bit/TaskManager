import { useState } from 'react'
import toast from 'react-hot-toast'
import { useTasks } from '../../context/TaskContext'

const STATUS_OPTIONS = [
  { value: 0, label: 'Novo' },
  { value: 1, label: 'Em Andamento' },
  { value: 2, label: 'Finalizado' },
]

export default function TaskModal({ task = null, onClose }) {
  const { createTask, updateTask } = useTasks()
  const isEditing = !!task

  const [form, setForm] = useState({
    title: task?.title ?? '',
    description: task?.description ?? '',
    status: task?.statusValue ?? 0,
  })
  const [saving, setSaving] = useState(false)
  const [errors, setErrors] = useState({})

  const validate = () => {
    const errs = {}
    if (!form.title.trim()) errs.title = 'Título é obrigatório'
    else if (form.title.length > 200) errs.title = 'Máximo 200 caracteres'
    if (form.description.length > 1000) errs.description = 'Máximo 1000 caracteres'
    setErrors(errs)
    return Object.keys(errs).length === 0
  }

  const handleChange = (e) => {
    const { name, value } = e.target
    setForm((prev) => ({ ...prev, [name]: value }))
    if (errors[name]) setErrors((prev) => ({ ...prev, [name]: undefined }))
  }

  const handleSubmit = async () => {
    if (!validate()) return
    setSaving(true)
    try {
      if (isEditing) {
        await updateTask(task.id, {
          title: form.title.trim(),
          description: form.description.trim() || null,
          status: Number(form.status),
        })
      } else {
        await createTask({
          title: form.title.trim(),
          description: form.description.trim() || null,
        })
      }
      onClose()
    } catch (err) {
      const msg = err.response?.data?.error || 'Erro ao salvar tarefa'
      toast.error(msg)
    } finally {
      setSaving(false)
    }
  }

  const handleOverlayClick = (e) => {
    if (e.target === e.currentTarget) onClose()
  }

  return (
    <div className="modal-overlay" onClick={handleOverlayClick}>
      <div className="modal" role="dialog" aria-modal="true">
        <div className="modal__header">
          <h2 className="modal__title">
            {isEditing ? '✏️ Editar Tarefa' : '➕ Nova Tarefa'}
          </h2>
          <button className="modal__close" onClick={onClose} aria-label="Fechar">✕</button>
        </div>

        <div className="modal__body">
          <div className="form-group">
            <label htmlFor="title">Título *</label>
            <input
              id="title"
              name="title"
              className="form-control"
              value={form.title}
              onChange={handleChange}
              placeholder="Digite o título da tarefa"
              autoFocus
            />
            {errors.title && <span style={{ color: 'var(--danger)', fontSize: '.8rem' }}>{errors.title}</span>}
          </div>

          <div className="form-group">
            <label htmlFor="description">Descrição</label>
            <textarea
              id="description"
              name="description"
              className="form-control"
              value={form.description}
              onChange={handleChange}
              placeholder="Descreva a tarefa (opcional)"
              rows={3}
            />
            {errors.description && <span style={{ color: 'var(--danger)', fontSize: '.8rem' }}>{errors.description}</span>}
          </div>

          {isEditing && (
            <div className="form-group">
              <label htmlFor="status">Status</label>
              <select
                id="status"
                name="status"
                className="form-control"
                value={form.status}
                onChange={handleChange}
              >
                {STATUS_OPTIONS.map((opt) => (
                  <option key={opt.value} value={opt.value}>{opt.label}</option>
                ))}
              </select>
            </div>
          )}
        </div>

        <div className="modal__footer">
          <button className="btn-secondary" onClick={onClose} disabled={saving}>
            Cancelar
          </button>
          <button className="btn-primary" onClick={handleSubmit} disabled={saving}>
            {saving ? '⏳ Salvando...' : isEditing ? '💾 Salvar' : '➕ Criar'}
          </button>
        </div>
      </div>
    </div>
  )
}
