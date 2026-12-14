import http from './http'

// Admin quan ly danh muc + dich vu (backend: AdminCategoriesController, AdminServicesController)

// ----- Danh muc -----
export async function listCategories() {
  const { data } = await http.get('/admin/categories')
  return data
}

export async function createCategory(payload) {
  const { data } = await http.post('/admin/categories', payload)
  return data
}

export async function updateCategory(id, payload) {
  const { data } = await http.put(`/admin/categories/${id}`, payload)
  return data
}

// ----- Dich vu -----
export async function listServices({ page = 1, pageSize = 20, q = '', categoryId = null, isActive = null } = {}) {
  const params = { page, pageSize }
  if (q?.trim()) params.q = q.trim()
  if (categoryId) params.categoryId = categoryId
  if (isActive !== null) params.isActive = isActive
  const { data } = await http.get('/admin/services', { params })
  return data
}

export async function createService(payload) {
  const { data } = await http.post('/admin/services', payload)
  return data
}

export async function updateService(id, payload) {
  const { data } = await http.put(`/admin/services/${id}`, payload)
  return data
}

export async function uploadServiceImage(id, file) {
  const form = new FormData()
  form.append('file', file)
  const { data } = await http.post(`/admin/services/${id}/image`, form)
  return data
}

export async function removeServiceImage(id) {
  const { data } = await http.delete(`/admin/services/${id}/image`)
  return data
}

// Chuyen dich vu (tu API) -> body de PUT (dung khi chi bat/tat)
export function toServicePayload(s, overrides = {}) {
  return {
    name: s.name,
    description: s.description,
    categoryId: s.categoryId,
    pricingType: s.pricingType,
    price: s.price,
    durationMinutes: s.durationMinutes,
    minQuantity: s.minQuantity,
    maxQuantity: s.maxQuantity,
    isActive: s.isActive,
    ...overrides,
  }
}
