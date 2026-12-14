import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import * as authApi from '../services/authApi'
import { tokenStorage } from '../services/tokenStorage'
import { ROLE_HOME } from '../utils/roles'

export const useAuthStore = defineStore('auth', () => {
  const token = ref(tokenStorage.getToken())
  const user = ref(tokenStorage.getUser())
  let initPromise = null

  const isAuthenticated = computed(() => !!token.value && !!user.value)
  const role = computed(() => user.value?.role ?? null)
  const homeRoute = computed(() => ROLE_HOME[role.value] ?? '/')

  function setSession(data) {
    token.value = data.accessToken
    user.value = data.user
    tokenStorage.save(data.accessToken, data.expiresAtUtc, data.user)
  }

  function clearSession() {
    token.value = null
    user.value = null
    tokenStorage.clear()
  }

  function setUser(value) {
    user.value = value
    tokenStorage.saveUser(value)
  }

  // Goi mot lan khi mo app: bo token het han, lay lai thong tin user moi nhat tu server.
  function init() {
    if (!initPromise) {
      initPromise = (async () => {
        if (!token.value) return
        if (tokenStorage.isExpired()) {
          clearSession()
          return
        }
        try {
          setUser(await authApi.getMe({ skipAuthRedirect: true }))
        } catch (error) {
          // 401: token khong con hop le -> dang xuat. Loi mang: giu user da luu de van dung duoc.
          if (error.response?.status === 401) clearSession()
        }
      })()
    }
    return initPromise
  }

  async function login(email, password) {
    const data = await authApi.login(email.trim(), password)
    setSession(data)
    return data.user
  }

  // Dang ky xong tu dang nhap luon (backend khong cap token khi dang ky, D24)
  async function register(payload) {
    await authApi.register(payload)
    return login(payload.email, payload.password)
  }

  async function refreshMe() {
    setUser(await authApi.getMe())
    return user.value
  }

  async function updateProfile(payload) {
    setUser(await authApi.updateProfile(payload))
    return user.value
  }

  async function changePassword(currentPassword, newPassword) {
    await authApi.changePassword(currentPassword, newPassword)
  }

  function logout() {
    clearSession()
  }

  return {
    token, user, isAuthenticated, role, homeRoute,
    init, login, register, refreshMe, updateProfile, changePassword, logout, clearSession,
  }
})
