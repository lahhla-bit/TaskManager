import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { authApi } from '../api/authApi'
import { AuthProvider } from '../context/AuthContext'
import { buildHttpError, buildResponse } from '../test/factories'
import LoginPage from './LoginPage'

const renderPage = () =>
  render(
    <MemoryRouter>
      <AuthProvider>
        <LoginPage />
      </AuthProvider>
    </MemoryRouter>,
  )

const submit = async (username: string, password: string, button: string) => {
  await userEvent.type(screen.getByLabelText('Usuário'), username)
  await userEvent.type(screen.getByLabelText('Senha'), password)
  await userEvent.click(screen.getByRole('button', { name: button }))
}

describe('LoginPage', () => {
  it('salva a sessão após o login', async () => {
    const session = { token: 'token-1', refreshToken: 'refresh-1', username: 'ana' }
    vi.spyOn(authApi, 'login').mockResolvedValue(buildResponse(session))
    renderPage()

    await submit('ana', 'password123', 'Entrar')

    expect(localStorage.getItem('token')).toBe('token-1')
    expect(localStorage.getItem('refreshToken')).toBe('refresh-1')
  })

  it('exibe a mensagem da API quando as credenciais são inválidas', async () => {
    vi.spyOn(authApi, 'login').mockRejectedValue(
      buildHttpError(401, { error: 'Usuário ou senha inválidos' }),
    )
    renderPage()

    await submit('ana', 'errada', 'Entrar')

    expect(await screen.findByText('Usuário ou senha inválidos')).toBeInTheDocument()
  })

  it('avisa quando o limite de tentativas é atingido', async () => {
    vi.spyOn(authApi, 'login').mockRejectedValue(buildHttpError(429, 'API calls quota exceeded!'))
    renderPage()

    await submit('ana', 'errada', 'Entrar')

    expect(await screen.findByText(/Muitas tentativas/)).toBeInTheDocument()
  })

  it('valida o tamanho da senha no cadastro sem chamar a API', async () => {
    const register = vi.spyOn(authApi, 'register')
    renderPage()
    await userEvent.click(screen.getByRole('button', { name: 'Criar agora' }))

    await submit('ana', '123', 'Criar Conta')

    expect(screen.getByText('Senha mínima de 6 caracteres')).toBeInTheDocument()
    expect(register).not.toHaveBeenCalled()
  })
})
