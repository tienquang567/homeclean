import http from './http'

// Admin xem va duyet nhan vien (backend: AdminWorkersController)
export async function listWorkers({ page = 1, pageSize = 20, status = null, q = '' } = {}) {
  const params = { page, pageSize }
  if (status) params.status = status
  if (q?.trim()) params.q = q.trim()
  const { data } = await http.get('/admin/workers', { params })
  return data // { items, total, page, pageSize }
}

export async function getWorker(id) {
  const { data } = await http.get(`/admin/workers/${id}`)
  return data
}

export async function approveWorker(id) {
  const { data } = await http.patch(`/admin/workers/${id}/approve`)
  return data
}

export async function rejectWorker(id, reason) {
  const { data } = await http.patch(`/admin/workers/${id}/reject`, { reason })
  return data
}

export async function suspendWorker(id, reason) {
  const { data } = await http.patch(`/admin/workers/${id}/suspend`, { reason })
  return data
}

export async function reactivateWorker(id) {
  const { data } = await http.patch(`/admin/workers/${id}/reactivate`)
  return data
}
