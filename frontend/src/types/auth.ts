export interface Credentials {
  username: string
  password: string
}

export interface AuthResponse {
  token: string
  refreshToken: string
  username: string
}
