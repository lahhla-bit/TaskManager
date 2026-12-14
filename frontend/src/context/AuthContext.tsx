import { createContext, useContext, useState, useCallback } from 'react'
import { useNavigate } from 'react-router-dom'
import toast from 'react-hot-toast'
import { authApi } from '../api/authApi'
import { endSession, getToken, saveSession } from '../api/session'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [username, setUsername] = useState(() => localStorage.getItem('username') || null)
  const [loading, setLoading] = useState(false)
  const navigate = useNavigate()

  const isAuthenticated = !!getToken()

  const login = useCallback(async (credentials) => {
    setLoading(true)
    try {
      const { data } = await authApi.login(credentials)
      saveSession(data)
      setUsername(data.username)
      toast.success(`Bem-vindo, ${data.username}!`)
      navigate('/')
    } catch (err) {
      const msg = err.response?.data?.error || 'Erro ao fazer login'
      toast.error(msg)
      throw err
    } finally {
      setLoading(false)
    }
  }, [navigate])

  const register = useCallback(async (credentials) => {
    setLoading(true)
    try {
      const { data } = await authApi.register(credentials)
      saveSession(data)
      setUsername(data.username)
      toast.success('Conta criada com sucesso!')
      navigate('/')
    } catch (err) {
      const msg = err.response?.data?.error || 'Erro ao criar conta'
      toast.error(msg)
      throw err
    } finally {
      setLoading(false)
    }
  }, [navigate])

  const logout = useCallback(async () => {
    await endSession()
    setUsername(null)
    navigate('/login')
    toast.success('Até logo!')
  }, [navigate])

  return (
    <AuthContext.Provider value={{ username, isAuthenticated, loading, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export const useAuth = () => {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
