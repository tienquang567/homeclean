import http from './http'

// Du lieu cong khai (backend: CatalogController)
export async function getCategories() {
  const { data } = await http.get('/categories')
  return data
}

export async function getDistricts() {
  const { data } = await http.get('/districts')
  return data // [{ id, name }]
}

export async function getServices({ page = 1, pageSize = 12, q = '', categoryId = null } = {}) {
  const params = { page, pageSize }
  if (q?.trim()) params.q = q.trim()
  if (categoryId) params.categoryId = categoryId
  const { data } = await http.get('/services', { params })
  return data // { items, total, page, pageSize }
}

export async function getService(id) {
  const { data } = await http.get(`/services/${id}`)
  return data
}
