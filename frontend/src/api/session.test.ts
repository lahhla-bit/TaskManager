import { beforeEach, describe, expect, it, vi } from 'vitest'
import { endSession, getFreshToken, getToken, refreshSession, saveSession } from './session'

const { post } = vi.hoisted(() => ({ post: vi.fn() }))
vi.mock('axios', () => ({ default: { create: () => ({ post }) } }))

const SIX_MINUTES = 6 * 60 * 1000
const renewed = { token: 'token-2', refreshToken: 'refresh-2', username: 'ana' }

const ageSession = () => localStorage.setItem('tokenSavedAt', String(Date.now() - SIX_MINUTES))

describe('session', () => {
  beforeEach(() => {
    post.mockReset()
    saveSession({ token: 'token-1', refreshToken: 'refresh-1', username: 'ana' })
  })

  it('usa o token atual enquanto ele é recente', async () => {
    expect(await getFreshToken()).toBe('token-1')
    expect(post).not.toHaveBeenCalled()
  })

  it('renova o token antes que ele expire', async () => {
    ageSession()
    post.mockResolvedValue({ data: renewed })

    expect(await getFreshToken()).toBe('token-2')
    expect(post).toHaveBeenCalledWith('/auth/refresh', { refreshToken: 'refresh-1' })
    expect(localStorage.getItem('refreshToken')).toBe('refresh-2')
  })

  it('renova uma única vez quando há requisições simultâneas', async () => {
    ageSession()
    post.mockResolvedValue({ data: renewed })

    const tokens = await Promise.all([getFreshToken(), getFreshToken(), getFreshToken()])

    expect(tokens).toEqual(['token-2', 'token-2', 'token-2'])
    expect(post).toHaveBeenCalledTimes(1)
  })

  it('retorna null quando a sessão não pode ser renovada', async () => {
    post.mockRejectedValue(new Error('401'))

    expect(await refreshSession('token-1')).toBeNull()
  })

  it('aproveita o token renovado por outra aba quando a própria renovação falha', async () => {
    post.mockImplementation(() => {
      saveSession(renewed)
      return Promise.reject(new Error('401'))
    })

    expect(await refreshSession('token-1')).toBe('token-2')
  })

  it('limpa a sessão e revoga o refresh token no logout, mesmo se a API falhar', async () => {
    post.mockRejectedValue(new Error('offline'))

    await endSession()

    expect(getToken()).toBeNull()
    expect(localStorage).toHaveLength(0)
    expect(post).toHaveBeenCalledWith('/auth/revoke', { refreshToken: 'refresh-1' })
  })
})
