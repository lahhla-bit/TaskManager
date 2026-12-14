import axios from 'axios'
import type { AuthResponse } from '../types/auth'

export const API_URL = import.meta.env.VITE_API_URL || '/api'

const REFRESH_AFTER_MS = 5 * 60 * 1000
const CROSS_TAB_SYNC_DELAY_MS = 200
const REQUEST_TIMEOUT_MS = 10_000
const SESSION_KEYS = ['token', 'refreshToken', 'tokenSavedAt', 'username']

const client = axios.create({ baseURL: API_URL, timeout: REQUEST_TIMEOUT_MS })

let queue: Promise<unknown> = Promise.resolve()

function withLock<T>(fn: () => Promise<T>): Promise<T> {
  if ('locks' in navigator) return navigator.locks.request('session', fn)
  const run = queue.then(fn)
  queue = run.catch(() => undefined)
  return run
}

const wait = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms))

export const getToken = () => localStorage.getItem('token')

export const getUsername = () => localStorage.getItem('username')

export function saveSession({ token, refreshToken, username }: AuthResponse) {
  localStorage.setItem('token', token)
  localStorage.setItem('refreshToken', refreshToken)
  localStorage.setItem('tokenSavedAt', String(Date.now()))
  localStorage.setItem('username', username)
}

export function clearSession() {
  SESSION_KEYS.forEach((key) => localStorage.removeItem(key))
}

export function refreshSession(staleToken: string | null): Promise<string | null> {
  return withLock(async () => {
    const currentToken = getToken()
    if (currentToken !== staleToken) return currentToken

    const refreshToken = localStorage.getItem('refreshToken')
    if (!refreshToken) return null

    try {
      const { data } = await client.post<AuthResponse>('/auth/refresh', { refreshToken })
      saveSession(data)
      return data.token
    } catch {
      await wait(CROSS_TAB_SYNC_DELAY_MS)
      const latestToken = getToken()
      return latestToken !== staleToken ? latestToken : null
    }
  })
}

export async function getFreshToken(): Promise<string | null> {
  const token = getToken()
  if (!token) return null
  const tokenAge = Date.now() - Number(localStorage.getItem('tokenSavedAt'))
  if (tokenAge < REFRESH_AFTER_MS) return token
  return (await refreshSession(token)) ?? token
}

export async function endSession() {
  const refreshToken = await withLock(() => {
    const stored = localStorage.getItem('refreshToken')
    clearSession()
    return Promise.resolve(stored)
  })
  if (refreshToken) client.post('/auth/revoke', { refreshToken }).catch(() => undefined)
}
