import { createApp } from 'vue'
import { createPinia } from 'pinia'
import 'vuetify/styles' // CSS nen cua Vuetify: reset, chu, lop tien ich (mb-4, d-flex, text-h5...)
import '@mdi/font/css/materialdesignicons.css'
// Font dong goi san, khong can mang (D54)
import '@fontsource/be-vietnam-pro/400.css'
import '@fontsource/be-vietnam-pro/500.css'
import '@fontsource/be-vietnam-pro/600.css'
import '@fontsource/be-vietnam-pro/700.css'
import './styles/main.css'
import App from './App.vue'
import router from './router'
import vuetify from './plugins/vuetify'
import { setUnauthorizedHandler } from './services/http'
import { useAuthStore } from './stores/auth'

const app = createApp(App)
const pinia = createPinia()
app.use(pinia)

// Token het han hoac tai khoan bi khoa (API tra 401) -> dang xuat va ve trang dang nhap
setUnauthorizedHandler(() => {
  const auth = useAuthStore(pinia)
  if (!auth.isAuthenticated) return
  auth.clearSession()
  const current = router.currentRoute.value
  if (current.name !== 'login') {
    router.push({ name: 'login', query: { redirect: current.fullPath, expired: '1' } })
  }
})

app.use(router).use(vuetify).mount('#app')
