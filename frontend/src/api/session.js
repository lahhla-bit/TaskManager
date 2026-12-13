import axios from 'axios'

export const API_URL = import.meta.env.VITE_API_URL || '/api'

const REFRESH_AFTER_MS = 5 * 60 * 1000

const KEYS = ['token', 'refreshToken', 'tokenSavedAt', 'username']

const client = axios.create({ baseURL: API_URL, timeout: 10000 })

let queue = Promise.resolve()

function withLock(fn) {
  if (navigator.locks) return navigator.locks.request('session', fn)
  const run = queue.then(fn)
  queue = run.catch(() => {})
  return run
}

export const getToken = () => localStorage.getItem('token')

export function saveSession({ token, refreshToken, username }) {
  localStorage.setItem('token', token)
  localStorage.setItem('refreshToken', refreshToken)
  localStorage.setItem('tokenSavedAt', String(Date.now()))
  localStorage.setItem('username', username)
}

export function clearSession() {
  KEYS.forEach((key) => localStorage.removeItem(key))
}

export function refreshSession(staleToken) {
  return withLock(async () => {
    const current = getToken()
    if (current !== staleToken) return current

    const refreshToken = localStorage.getItem('refreshToken')
    if (!refreshToken) return null

    try {
      const { data } = await client.post('/auth/refresh', { refreshToken })
      saveSession(data)
      return data.token
    } catch {
      await new Promise((resolve) => setTimeout(resolve, 200))
      const latest = getToken()
      return latest !== staleToken ? latest : null
    }
  })
}

export async function getFreshToken() {
  const token = getToken()
  if (!token) return null
  const age = Date.now() - Number(localStorage.getItem('tokenSavedAt'))
  if (age < REFRESH_AFTER_MS) return token
  return (await refreshSession(token)) ?? token
}

export async function endSession() {
  const refreshToken = await withLock(async () => {
    const stored = localStorage.getItem('refreshToken')
    clearSession()
    return stored
  })
  if (refreshToken) client.post('/auth/revoke', { refreshToken }).catch(() => {})
}
