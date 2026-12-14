<script setup>
import { useAuthStore } from '../stores/auth'

const auth = useAuthStore()
</script>

<template>
  <v-container class="py-12 text-center" style="max-width: 760px">
    <v-icon icon="mdi-broom" size="64" color="primary" />
    <h1 class="text-h4 my-4">Dịch vụ dọn dẹp tại nhà – Hà Nội</h1>
    <p class="text-body-1 mb-6">
      Chọn dịch vụ, chọn giờ – nhân viên gần bạn sẽ nhận việc. Giá rõ ràng do nền tảng niêm yết. (Trang chủ tạm thời – danh sách dịch vụ sẽ có ở lát S3.)
    </p>
    <div v-if="!auth.isAuthenticated" class="d-flex justify-center ga-3 flex-wrap">
      <v-btn color="primary" size="large" :to="{ name: 'register' }">Đăng ký đặt dịch vụ</v-btn>
      <v-btn variant="outlined" size="large" :to="{ name: 'register', query: { type: 'Worker' } }">Trở thành nhân viên</v-btn>
    </div>
    <v-btn v-else color="primary" size="large" :to="auth.homeRoute">Vào trang của tôi</v-btn>
  </v-container>
</template>
