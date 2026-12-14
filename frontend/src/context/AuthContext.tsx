import { createContext, useCallback, useContext, useState, type ReactNode } from 'react'
import toast from 'react-hot-toast'
import { useNavigate } from 'react-router-dom'
import { authApi } from '../api/authApi'
import { endSession, getToken, getUsername, saveSession } from '../api/session'
import type { AuthResponse, Credentials } from '../types/auth'

interface AuthContextValue {
  username: string | null
  isAuthenticated: boolean
  loading: boolean
  login: (credentials: Credentials) => Promise<void>
  register: (credentials: Credentials) => Promise<void>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [username, setUsername] = useState(getUsername)
  const [loading, setLoading] = useState(false)
  const navigate = useNavigate()

  const isAuthenticated = !!getToken()

  const authenticate = useCallback(
    async (request: () => Promise<{ data: AuthResponse }>) => {
      setLoading(true)
      try {
        const { data } = await request()
        saveSession(data)
        setUsername(data.username)
        await navigate('/')
        return data
      } finally {
        setLoading(false)
      }
    },
    [navigate],
  )

  const login = useCallback(
    async (credentials: Credentials) => {
      const data = await authenticate(() => authApi.login(credentials))
      toast.success(`Bem-vindo, ${data.username}!`)
    },
    [authenticate],
  )

  const register = useCallback(
    async (credentials: Credentials) => {
      await authenticate(() => authApi.register(credentials))
      toast.success('Conta criada com sucesso!')
    },
    [authenticate],
  )

  const logout = useCallback(async () => {
    await endSession()
    setUsername(null)
    await navigate('/login')
    toast.success('Até logo!')
  }, [navigate])

  return (
    <AuthContext.Provider value={{ username, isAuthenticated, loading, login, register, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used within AuthProvider')
  return context
}
