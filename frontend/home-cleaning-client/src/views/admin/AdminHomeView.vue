<script setup>
import { useAuthStore } from '../../stores/auth'

const auth = useAuthStore()
</script>

<template>
  <h1 class="text-h5 mb-4">Xin chào, {{ auth.user?.fullName }}</h1>
  <v-card>
    <v-card-text>
      Trang quản trị. Duyệt nhân viên (S2), quản lý danh mục – dịch vụ – đơn giá (S3), quản lý đơn và người dùng (S7) sẽ được thêm vào menu bên trái.
    </v-card-text>
  </v-card>
</template>
