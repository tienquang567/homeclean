import http from './http'

// Goi API xac thuc (backend: AuthController, UsersController)
export async function register(payload) {
  const { data } = await http.post('/auth/register', payload)
  return data
}

export async function login(email, password) {
  const { data } = await http.post('/auth/login', { email, password })
  return data // { accessToken, expiresAtUtc, user }
}

export async function getMe(options = {}) {
  const { data } = await http.get('/auth/me', options)
  return data
}

export async function updateProfile(payload) {
  const { data } = await http.put('/users/me', payload)
  return data
}

export async function changePassword(currentPassword, newPassword) {
  await http.post('/auth/change-password', { currentPassword, newPassword })
}
