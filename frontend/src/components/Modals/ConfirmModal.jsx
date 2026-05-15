import { useState } from 'react'

export default function ConfirmModal({ title, message, confirmLabel = 'Excluir', onConfirm, onClose }) {
  const [loading, setLoading] = useState(false)

  const handleConfirm = async () => {
    setLoading(true)
    try {
      await onConfirm()
      onClose()
    } finally {
      setLoading(false)
    }
  }

  const handleOverlayClick = (e) => {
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
