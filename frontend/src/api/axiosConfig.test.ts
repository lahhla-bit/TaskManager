import type { InternalAxiosRequestConfig } from 'axios'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { buildHttpError, buildResponse } from '../test/factories'
import api from './axiosConfig'
import * as session from './session'

const adapter = vi.fn()

const respondUnauthorized = (config: InternalAxiosRequestConfig) => {
  const error = buildHttpError(401)
  error.config = config
  return Promise.reject(error)
}

const sentTokens = () =>
  adapter.mock.calls.map(([config]) => (config as InternalAxiosRequestConfig).headers.Authorization)

describe('api', () => {
  beforeEach(() => {
    adapter.mockReset()
    api.defaults.adapter = adapter
    vi.stubGlobal('location', { href: '/' })
    session.saveSession({ token: 'token-1', refreshToken: 'refresh-1', username: 'ana' })
  })

  afterEach(() => vi.unstubAllGlobals())

  it('envia o token nas requisições', async () => {
    adapter.mockResolvedValue(buildResponse([]))

    await api.get('/tasks')

    expect(sentTokens()).toEqual(['Bearer token-1'])
  })

  it('renova a sessão e repete a requisição ao receber 401', async () => {
    vi.spyOn(session, 'refreshSession').mockResolvedValue('token-2')
    adapter.mockImplementationOnce(respondUnauthorized).mockResolvedValueOnce(buildResponse('ok'))

    const { data } = await api.get<string>('/tasks')

    expect(data).toBe('ok')
    expect(sentTokens()).toEqual(['Bearer token-1', 'Bearer token-2'])
  })

  it('encerra a sessão quando não consegue renovar', async () => {
    vi.spyOn(session, 'refreshSession').mockResolvedValue(null)
    adapter.mockImplementation(respondUnauthorized)

    await expect(api.get('/tasks')).rejects.toThrow()

    expect(session.getToken()).toBeNull()
    expect(window.location.href).toBe('/login')
  })

  it('não trata credenciais inválidas como sessão expirada', async () => {
    const refresh = vi.spyOn(session, 'refreshSession')
    adapter.mockImplementation(respondUnauthorized)

    await expect(api.post('/auth/login', {})).rejects.toThrow()

    expect(refresh).not.toHaveBeenCalled()
    expect(window.location.href).toBe('/')
  })
})
