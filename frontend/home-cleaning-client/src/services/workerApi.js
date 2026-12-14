import http from './http'

// Nhan vien: ho so + khu vuc lam viec cua chinh minh (backend: WorkersController)
export async function getMyWorkerProfile() {
  const { data } = await http.get('/workers/me/profile')
  return data
}

export async function updateMyWorkerProfile(payload) {
  const { data } = await http.put('/workers/me/profile', payload)
  return data
}
