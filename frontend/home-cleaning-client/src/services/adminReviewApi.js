import http from './http'

// Admin xem va an/hien danh gia (backend: AdminReviewsController, D49)
export async function listReviews({ page = 1, pageSize = 20, isVisible = null, rating = null } = {}) {
  const params = { page, pageSize }
  if (isVisible !== null) params.isVisible = isVisible
  if (rating) params.rating = rating
  const { data } = await http.get('/admin/reviews', { params })
  return data // { items, total, page, pageSize }
}

export async function setReviewVisibility(id, isVisible) {
  const { data } = await http.patch(`/admin/reviews/${id}/visibility`, { isVisible })
  return data
}
