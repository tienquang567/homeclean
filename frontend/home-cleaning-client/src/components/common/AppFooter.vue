<script setup>
import { useAuthStore } from '../../stores/auth'
import { APP_NAME } from '../../utils/brand'

const auth = useAuthStore()
const year = new Date().getFullYear()
</script>

<template>
  <footer class="footer">
    <v-container class="d-flex flex-column flex-md-row align-md-center justify-space-between ga-6 py-10" style="max-width: 1280px">
      <div>
        <div class="text-h6 text-white">{{ APP_NAME }}</div>
        <p class="text-caption mt-1">Đặt lịch dọn dẹp tại nhà ở 12 quận nội thành Hà Nội.</p>
      </div>
      <nav aria-label="Liên kết cuối trang" class="d-flex flex-wrap align-center ga-6 text-caption">
        <router-link :to="{ name: 'services' }">Dịch vụ</router-link>
        <template v-if="!auth.isAuthenticated">
          <router-link :to="{ name: 'register', query: { type: 'Worker' } }">Trở thành nhân viên</router-link>
          <router-link :to="{ name: 'login' }">Đăng nhập</router-link>
        </template>
        <router-link v-else :to="auth.homeRoute">Trang của tôi</router-link>
        <span>© {{ year }} {{ APP_NAME }}</span>
      </nav>
    </v-container>
  </footer>
</template>

<style scoped>
.footer {
  background: rgb(var(--v-theme-ink));
  color: #94a3b8;
}
.footer a {
  color: #cbd5e1;
  text-decoration: none;
}
.footer a:hover {
  color: #fff;
}
</style>
