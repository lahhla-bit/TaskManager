import { isAxiosError } from 'axios'

const TOO_MANY_REQUESTS = 429

export function getErrorMessage(error: unknown, fallback: string): string {
  if (!isAxiosError<{ error?: string }>(error)) return fallback
  if (error.response?.status === TOO_MANY_REQUESTS) {
    return 'Muitas tentativas. Aguarde um minuto e tente novamente.'
  }
  return error.response?.data?.error ?? fallback
}
