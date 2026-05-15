import { useAuth } from '../../context/AuthContext'

export default function Header() {
  const { username, logout } = useAuth()

  return (
    <header className="header">
      <span className="header__brand">Task Manager</span>
      <div className="header__user">
        <span>👤 {username}</span>
        <button className="btn-logout" onClick={logout}>Sair</button>
      </div>
    </header>
  )
}
