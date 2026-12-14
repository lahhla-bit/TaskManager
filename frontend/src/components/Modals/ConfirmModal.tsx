import { useState, type MouseEvent } from 'react'
import toast from 'react-hot-toast'
import { getErrorMessage } from '../../utils/getErrorMessage'

interface ConfirmModalProps {
  title: string
  message: string
  confirmLabel?: string
  onConfirm: () => Promise<void>
  onClose: () => void
}

export default function ConfirmModal({
  title,
  message,
  confirmLabel = 'Excluir',
  onConfirm,
  onClose,
}: ConfirmModalProps) {
  const [loading, setLoading] = useState(false)

  const handleConfirm = async () => {
    setLoading(true)
    try {
      await onConfirm()
      onClose()
    } catch (error) {
      toast.error(getErrorMessage(error, 'Erro ao excluir tarefa'))
      setLoading(false)
    }
  }

  const handleOverlayClick = (e: MouseEvent) => {
    if (e.target === e.currentTarget) onClose()
  }

  return (
    <div className="modal-overlay" onClick={handleOverlayClick}>
      <div className="modal modal--sm" role="dialog" aria-modal="true" aria-labelledby="confirm-title">
        <div className="modal__header">
          <h2 className="modal__title" id="confirm-title">{title}</h2>
          <button className="modal__close" onClick={onClose} aria-label="Fechar">✕</button>
        </div>

        <div className="modal__body">
          <p style={{ fontSize: '.9rem', color: 'var(--text-muted)', lineHeight: 1.5 }}>{message}</p>
        </div>

        <div className="modal__footer">
          <button className="btn-secondary" onClick={onClose} disabled={loading}>
            Cancelar
          </button>
          <button className="btn-danger" onClick={handleConfirm} disabled={loading}>
            {loading ? 'Excluindo...' : confirmLabel}
          </button>
        </div>
      </div>
    </div>
  )
}
