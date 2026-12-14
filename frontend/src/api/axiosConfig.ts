import axios, { type AxiosError, type AxiosRequestConfig } from 'axios'
import { API_URL, clearSession, getFreshToken, getToken, refreshSession } from './session'

const api = axios.create({
  baseURL: API_URL,
  headers: { 'Content-Type': 'application/json' },
})

const isAuthRequest = (config?: AxiosRequestConfig) => config?.url?.startsWith('/auth/') ?? false

api.interceptors.request.use(async (config) => {
  if (isAuthRequest(config)) return config
  const token = config.retryToken ?? (await getFreshToken())
  if (token) config.headers.Authorization = `Bearer ${token}`
  config.sentToken = token
  return config
})

api.interceptors.response.use(undefined, async (error: AxiosError) => {
  const { config, response } = error
  if (!config || response?.status !== 401 || isAuthRequest(config)) throw error

  if (!config.retryToken) {
    const token = await refreshSession(config.sentToken ?? null)
    if (token) return api({ ...config, retryToken: token })
  }

  const currentToken = getToken()
  if (!currentToken || currentToken === config.sentToken) {
    clearSession()
    window.location.href = '/login'
  }
  throw error
})

export default api
