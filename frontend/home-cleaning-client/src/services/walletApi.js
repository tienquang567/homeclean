import http from './http'

// Vi nhan vien + hoa hong (D56; backend: WorkerWalletController, AdminWalletController)

// ----- Nhan vien -----
export async function getMyWallet() {
  const { data } = await http.get('/workers/me/wallet')
  return data
}

export async function listMyWalletTransactions({ page = 1, pageSize = 10 } = {}) {
  const { data } = await http.get('/workers/me/wallet/transactions', { params: { page, pageSize } })
  return data // { items, total, page, pageSize }
}

export async function listMyWalletRequests({ page = 1, pageSize = 10 } = {}) {
  const { data } = await http.get('/workers/me/wallet/requests', { params: { page, pageSize } })
  return data
}

// type: 'Deposit' | 'Withdrawal'. So du chi doi khi Admin duyet.
export async function createWalletRequest(type, amount) {
  const { data } = await http.post('/workers/me/wallet/requests', { type, amount })
  return data
}

// ----- Admin -----
export async function getAdminWallet() {
  const { data } = await http.get('/admin/wallet')
  return data
}

export async function listWalletRequests({ page = 1, pageSize = 20, status = null } = {}) {
  const params = { page, pageSize }
  if (status) params.status = status
  const { data } = await http.get('/admin/wallet/requests', { params })
  return data
}

export async function listWalletTransactions({ page = 1, pageSize = 20, workerId = null } = {}) {
  const params = { page, pageSize }
  if (workerId) params.workerId = workerId
  const { data } = await http.get('/admin/wallet/transactions', { params })
  return data
}

export async function listWorkerWallets({ page = 1, pageSize = 20 } = {}) {
  const { data } = await http.get('/admin/wallet/workers', { params: { page, pageSize } })
  return data
}

export async function approveWalletRequest(id) {
  const { data } = await http.patch(`/admin/wallet/requests/${id}/approve`)
  return data
}

export async function rejectWalletRequest(id, reason) {
  const { data } = await http.patch(`/admin/wallet/requests/${id}/reject`, { reason })
  return data
}
