import axios from 'axios'

export const API_URL = import.meta.env.VITE_API_URL || '/api'

// O refresh token expira após 15 min sem uso, o mesmo prazo do access token. Esperar o 401
// seria tarde demais, então a renovação acontece durante o uso, a partir desta idade do token.
const REFRESH_AFTER_MS = 5 * 60 * 1000

const KEYS = ['token', 'refreshToken', 'tokenSavedAt', 'username']

// Cliente sem interceptors, para que renovar ou revogar não dispare outra renovação
const client = axios.create({ baseURL: API_URL, timeout: 10000 })

let queue = Promise.resolve()

// Cada refresh token só vale uma vez: serializa o acesso, inclusive entre abas
// (navigator.locks só existe em HTTPS/localhost; fora disso, serializa só nesta aba).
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

/** Troca `staleToken` por um novo. Retorna o token vigente, ou null se a sessão não pôde ser renovada. */
export function refreshSession(staleToken) {
  return withLock(async () => {
    const current = getToken()
    // Outra requisição ou aba já renovou (ou encerrou) a sessão enquanto esperávamos
    if (current !== staleToken) return current

    const refreshToken = localStorage.getItem('refreshToken')
    if (!refreshToken) return null

    try {
      const { data } = await client.post('/auth/refresh', { refreshToken })
      saveSession(data)
      return data.token
    } catch {
      // O localStorage chega às outras abas com atraso: talvez uma delas tenha acabado de renovar
      await new Promise((resolve) => setTimeout(resolve, 200))
      const latest = getToken()
      return latest !== staleToken ? latest : null
    }
  })
}

/** Token para a próxima requisição, renovado antes se já estiver envelhecendo. */
export async function getFreshToken() {
  const token = getToken()
  if (!token) return null
  const age = Date.now() - Number(localStorage.getItem('tokenSavedAt'))
  if (age < REFRESH_AFTER_MS) return token
  // Se a renovação falhar, o token atual ainda pode ser válido; quem decide é a API
  return (await refreshSession(token)) ?? token
}

/** Limpa a sessão local e revoga o refresh token no servidor, sem bloquear o logout se a API falhar. */
export async function endSession() {
  const refreshToken = await withLock(async () => {
    const stored = localStorage.getItem('refreshToken')
    clearSession()
    return stored
  })
  if (refreshToken) client.post('/auth/revoke', { refreshToken }).catch(() => {})
}
