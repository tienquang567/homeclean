import http from './http'

// Don cua khach (backend: BookingsController). Khach khong chon nhan vien (D28, D40).

// Body chung cho tinh thu + tao don. scheduledStart luon kem +07:00 (D40).
function toPayload(form) {
  return {
    serviceId: form.serviceId,
    scheduledStart: `${form.date}T${form.time}:00+07:00`,
    quantity: form.quantity === '' || form.quantity == null ? null : Number(form.quantity),
  }
}

export async function quoteBooking(form) {
  const { data } = await http.post('/bookings/quote', toPayload(form))
  return data // { totalPrice, durationMinutes, scheduledStart, scheduledEnd, expiresAt, ... }
}

export async function createBooking(form) {
  const { data } = await http.post('/bookings', {
    ...toPayload(form),
    districtId: form.districtId,
    addressDetail: form.addressDetail.trim(),
    contactName: form.contactName.trim(),
    contactPhone: form.contactPhone.trim(),
    note: form.note?.trim() || null,
    paymentMethod: form.paymentMethod,
    latitude: form.location?.lat ?? null,
    longitude: form.location?.lng ?? null,
  })
  return data
}

// So nhan vien gan diem ghim (D57): { radiusKm, inDistrict, withinRadius, nearestKm }
export async function getNearbyWorkers(districtId, { lat, lng }) {
  const { data } = await http.get('/bookings/nearby-workers', { params: { districtId, latitude: lat, longitude: lng } })
  return data
}

export async function listMyBookings({ page = 1, pageSize = 10, status = null } = {}) {
  const params = { page, pageSize }
  if (status) params.status = status
  const { data } = await http.get('/bookings', { params })
  return data // { items, total, page, pageSize }
}

export async function getMyBooking(id) {
  const { data } = await http.get(`/bookings/${id}`)
  return data
}

export async function cancelMyBooking(id, reason) {
  const { data } = await http.patch(`/bookings/${id}/cancel`, { reason: reason?.trim() || null })
  return data
}

// Danh gia nhan vien (D48): don Completed, trong 14 ngay, moi don mot lan
export async function reviewBooking(id, { rating, comment }) {
  const { data } = await http.post(`/bookings/${id}/review`, { rating, comment: comment?.trim() || null })
  return data
}
