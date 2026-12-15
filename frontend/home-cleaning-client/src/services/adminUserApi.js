import http from './http'

// Admin quan ly nguoi dung (AD-01, D50; backend: AdminUsersController)
export async function listUsers({ page = 1, pageSize = 20, role = null, isActive = null, q = '' } = {}) {
  const params = { page, pageSize }
  if (role) params.role = role
  if (isActive !== null && isActive !== undefined) params.isActive = isActive
  if (q?.trim()) params.q = q.trim()
  const { data } = await http.get('/admin/users', { params })
  return data // { items, total, page, pageSize }
}

export async function getUser(id) {
  const { data } = await http.get(`/admin/users/${id}`)
  return data
}

export async function lockUser(id) {
  const { data } = await http.patch(`/admin/users/${id}/lock`)
  return data
}

export async function unlockUser(id) {
  const { data } = await http.patch(`/admin/users/${id}/unlock`)
  return data
}
