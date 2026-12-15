import http from './http'

// Admin xem moi don va huy (BK-09, D51; backend: AdminBookingsController)
export async function listAdminBookings({
  page = 1, pageSize = 20, status = null, districtId = null, customerId = null, workerId = null, q = '', awaitingTransfer = false,
} = {}) {
  const params = { page, pageSize }
  if (status) params.status = status
  if (districtId) params.districtId = districtId
  if (customerId) params.customerId = customerId
  if (workerId) params.workerId = workerId
  if (q?.trim()) params.q = q.trim()
  if (awaitingTransfer) params.awaitingTransfer = true // da xong, khach chuyen khoan, cho xac nhan (D56)
  const { data } = await http.get('/admin/bookings', { params })
  return data // { items, total, page, pageSize }
}

export async function getAdminBooking(id) {
  const { data } = await http.get(`/admin/bookings/${id}`)
  return data
}

// Toi da 5 nhan vien gan nhat dang nhan duoc don Pending nay (D57)
export async function getNearestWorkers(id) {
  const { data } = await http.get(`/admin/bookings/${id}/nearest-workers`)
  return data
}

// HomeClean da nhan tien khach chuyen khoan -> don da thanh toan, cong vi nhan vien (D56)
export async function confirmTransfer(id) {
  const { data } = await http.patch(`/admin/bookings/${id}/confirm-transfer`)
  return data
}

// Ly do bat buoc (5-500 ky tu), khach va nhan vien deu thay
export async function cancelAdminBooking(id, reason) {
  const { data } = await http.patch(`/admin/bookings/${id}/cancel`, { reason })
  return data
}
