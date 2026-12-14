import axios from 'axios'
import { tokenStorage } from './tokenStorage'

// Dev: Vite proxy chuyen /api sang backend, nen khong can CORS va khong hard-code cong.
const http = axios.create({
  baseURL: '/api/v1',
  timeout: 15000,
})

// Tu gan JWT vao moi request neu da dang nhap
http.interceptors.request.use((config) => {
  const token = tokenStorage.getToken()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

// Khi API tra 401 cho mot request CO token (token het han / tai khoan bi khoa) -> goi handler de dang xuat.
// Handler do main.js dang ky (tranh import vong store <-> http).
let onUnauthorized = null
export function setUnauthorizedHandler(fn) {
  onUnauthorized = fn
}

http.interceptors.response.use(
  (response) => response,
  (error) => {
    const config = error.config || {}
    if (error.response?.status === 401 && config.headers?.Authorization && !config.skipAuthRedirect && onUnauthorized) {
      onUnauthorized()
    }
    return Promise.reject(error)
  },
)

export default http
