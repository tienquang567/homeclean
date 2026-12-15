<script setup>
import { useRoute } from 'vue-router'
import { APP_NAME } from '../utils/brand'
import { heroImage } from '../utils/serviceImages'

// Dang nhap / Dang ky (D54): anh ben trai, form ben phai. Giu ?redirect= khi chuyen qua lai giua hai trang.
const route = useRoute()
const tabs = [
  { name: 'login', title: 'Đăng nhập' },
  { name: 'register', title: 'Đăng ký' },
]
const points = [
  { icon: 'mdi-shield-check-outline', text: 'Nhân viên được quản trị viên duyệt hồ sơ trước khi nhận việc.' },
  { icon: 'mdi-cash-check', text: 'Giá niêm yết, biết tổng tiền trước khi đặt.' },
  { icon: 'mdi-lock-outline', text: 'Địa chỉ và số điện thoại chỉ hiện với nhân viên đã nhận đơn.' },
]
</script>

<template>
  <v-main class="auth">
    <aside class="auth-side d-none d-md-flex" :style="{ backgroundImage: `url(${heroImage})` }">
      <router-link to="/" class="text-h5 text-white text-decoration-none">{{ APP_NAME }}</router-link>
      <div>
        <h2 class="text-h4 mb-3">Nhà sạch, đúng giờ, rõ giá.</h2>
        <p class="text-body-2 mb-6">Chọn dịch vụ và khung giờ, nhân viên trong khu vực của bạn sẽ nhận việc.</p>
        <div class="points pt-5">
          <div v-for="p in points" :key="p.icon" class="d-flex ga-3 mb-3 text-body-2">
            <v-icon :icon="p.icon" size="18" color="#5EEAD4" class="mt-1" />
            <span>{{ p.text }}</span>
          </div>
        </div>
      </div>
    </aside>

    <div class="auth-main">
      <div class="px-4 px-sm-10 d-flex align-center justify-space-between bg-surface border-b" style="height: 64px">
        <v-btn variant="text" prepend-icon="mdi-arrow-left" class="ml-n3" to="/">Về trang chủ</v-btn>
        <router-link to="/" class="text-h6 text-ink text-decoration-none d-md-none">{{ APP_NAME }}</router-link>
      </div>
      <div class="auth-form">
        <v-card class="pa-5 pa-sm-8 w-100" max-width="480">
          <nav class="switch mb-6" aria-label="Đăng nhập hoặc đăng ký">
            <router-link
              v-for="t in tabs"
              :key="t.name"
              :to="{ name: t.name, query: route.query.redirect ? { redirect: route.query.redirect } : {} }"
              :class="{ active: route.name === t.name }"
            >
              {{ t.title }}
            </router-link>
          </nav>
          <router-view />
        </v-card>
      </div>
    </div>
  </v-main>
</template>

<style scoped>
.auth {
  display: flex;
  min-height: 100vh;
}
.auth-side {
  position: sticky;
  top: 0;
  flex: 0 0 41.66%;
  height: 100vh;
  padding: 40px;
  flex-direction: column;
  justify-content: space-between;
  color: #e2e8f0;
  background-size: cover;
  background-position: center;
  box-shadow: inset 0 0 0 100vmax rgba(15, 23, 42, 0.68);
}
.points {
  border-top: 1px solid rgba(255, 255, 255, 0.2);
}
.auth-main {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
}
.auth-form {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 32px 16px;
}
.switch {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 4px;
  padding: 4px;
  border-radius: 8px;
  background: #f1f5f9;
}
.switch a {
  padding: 8px;
  border-radius: 6px;
  text-align: center;
  font-size: 0.8125rem;
  font-weight: 600;
  color: #475569;
  text-decoration: none;
}
.switch a.active {
  color: rgb(var(--v-theme-ink));
  background: #fff;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.15);
}
</style>
