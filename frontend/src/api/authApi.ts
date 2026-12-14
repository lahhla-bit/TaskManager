import type { AuthResponse, Credentials } from '../types/auth'
import api from './axiosConfig'

export const authApi = {
  login: (credentials: Credentials) => api.post<AuthResponse>('/auth/login', credentials),
  register: (credentials: Credentials) => api.post<AuthResponse>('/auth/register', credentials),
}
