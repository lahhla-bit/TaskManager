import axios from 'axios'
import { API_URL, clearSession, getFreshToken, getToken, refreshSession } from './session'

const api = axios.create({
  baseURL: API_URL,
  headers: { 'Content-Type': 'application/json' },
})

// Em /auth/*, 401 significa credenciais inválidas, e não sessão expirada
const isAuthRequest = (config) => config?.url?.startsWith('/auth/')

// Attach JWT em todos os requests
api.interceptors.request.use(async (config) => {
  if (isAuthRequest(config)) return config
  const token = config.retryToken ?? (await getFreshToken())
  if (token) config.headers.Authorization = `Bearer ${token}`
  config.sentToken = token
  return config
})

// Em 401, tenta renovar a sessão e repetir uma vez; se não der, volta para o login
api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const { config, response } = error
    if (response?.status !== 401 || isAuthRequest(config)) return Promise.reject(error)

    if (!config.retryToken) {
      const token = await refreshSession(config.sentToken)
      if (token) return api({ ...config, retryToken: token })
    }

    // Não derruba uma sessão nova, aberta enquanto esta requisição estava em andamento
    if (!getToken() || getToken() === config.sentToken) {
      clearSession()
      window.location.href = '/login'
    }
    return Promise.reject(error)
  }
)

export default api
