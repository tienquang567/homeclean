import http from './http'

// Phia nhan vien cua don (backend: JobsController, WorkerBookingsController; D43-D45)

// Viec moi trong khu vuc cua minh (chi nhan vien da duyet)
export async function listJobs({ page = 1, pageSize = 12, districtId = null, sort = 'Distance' } = {}) {
  const params = { page, pageSize, sort } // sort: Distance (gan truoc, D57) | Time
  if (districtId) params.districtId = districtId
  const { data } = await http.get('/jobs', { params })
  return data // { items, total, page, pageSize }
}

// Nhan viec: ai truoc duoc truoc; cham hon -> 409 BOOKING_ALREADY_TAKEN
export async function acceptJob(id) {
  const { data } = await http.post(`/jobs/${id}/accept`)
  return data
}

export async function listMyJobs({ page = 1, pageSize = 10, status = null } = {}) {
  const params = { page, pageSize }
  if (status) params.status = status
  const { data } = await http.get('/workers/me/bookings', { params })
  return data
}

export async function getMyJob(id) {
  const { data } = await http.get(`/workers/me/bookings/${id}`)
  return data
}

export async function startJob(id) {
  const { data } = await http.patch(`/workers/me/bookings/${id}/start`)
  return data
}

export async function completeJob(id) {
  const { data } = await http.patch(`/workers/me/bookings/${id}/complete`)
  return data
}

export async function markJobPaid(id) {
  const { data } = await http.patch(`/workers/me/bookings/${id}/paid`)
  return data
}

// Bo nhan (D46): con >= 4h truoc gio hen; tra 204, viec khong con la cua minh
export async function releaseJob(id, reason) {
  await http.patch(`/workers/me/bookings/${id}/release`, { reason: reason?.trim() || null })
}

// Danh gia cua khach ve minh (chi danh gia dang hien, D49)
export async function listMyReviews({ page = 1, pageSize = 10 } = {}) {
  const { data } = await http.get('/workers/me/reviews', { params: { page, pageSize } })
  return data
}
