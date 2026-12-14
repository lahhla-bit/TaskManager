import 'axios'

declare module 'axios' {
  interface AxiosRequestConfig {
    retryToken?: string
    sentToken?: string | null
  }
}
