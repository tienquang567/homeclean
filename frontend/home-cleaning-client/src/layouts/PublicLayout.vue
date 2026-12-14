<script setup>
import { useAuthStore } from '../stores/auth'
import UserMenu from '../components/common/UserMenu.vue'

// Layout cho trang cong khai (trang chu, dang nhap, dang ky)
const auth = useAuthStore()
</script>

<template>
  <v-app-bar color="primary" density="comfortable" flat>
    <v-app-bar-title>
      <router-link to="/" class="text-white text-decoration-none">
        <v-icon icon="mdi-broom" class="mr-1" />Dọn dẹp tại nhà
      </router-link>
    </v-app-bar-title>
    <v-btn variant="text" :to="{ name: 'services' }" class="mr-1">Dịch vụ</v-btn>
    <UserMenu v-if="auth.isAuthenticated" />
    <template v-else>
      <v-btn variant="text" :to="{ name: 'login' }">Đăng nhập</v-btn>
      <v-btn variant="outlined" class="mr-2" :to="{ name: 'register' }">Đăng ký</v-btn>
    </template>
  </v-app-bar>
  <v-main>
    <router-view />
  </v-main>
</template>
