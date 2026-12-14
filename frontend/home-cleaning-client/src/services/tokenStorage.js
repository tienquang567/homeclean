// Luu phien dang nhap trong localStorage (F1). Chi luu token + thong tin user, KHONG luu mat khau.
const KEY_TOKEN = 'hc.token'
const KEY_EXPIRES = 'hc.tokenExpiresAt'
const KEY_USER = 'hc.user'

export const tokenStorage = {
  getToken() {
    return localStorage.getItem(KEY_TOKEN)
  },
  getUser() {
    try {
      return JSON.parse(localStorage.getItem(KEY_USER) || 'null')
    } catch {
      return null
    }
  },
  isExpired() {
    const expires = localStorage.getItem(KEY_EXPIRES)
    return !expires || new Date(expires).getTime() <= Date.now()
  },
  save(token, expiresAtUtc, user) {
    localStorage.setItem(KEY_TOKEN, token)
    localStorage.setItem(KEY_EXPIRES, expiresAtUtc)
    localStorage.setItem(KEY_USER, JSON.stringify(user))
  },
  saveUser(user) {
    localStorage.setItem(KEY_USER, JSON.stringify(user))
  },
  clear() {
    localStorage.removeItem(KEY_TOKEN)
    localStorage.removeItem(KEY_EXPIRES)
    localStorage.removeItem(KEY_USER)
  },
}
