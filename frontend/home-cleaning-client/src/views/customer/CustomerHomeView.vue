<script setup>
import { useAuthStore } from '../../stores/auth'

const auth = useAuthStore()
</script>

<template>
  <h1 class="text-h5 mb-4">Xin chào, {{ auth.user?.fullName }}</h1>
  <v-card>
    <v-card-text>
      Đây là trang của khách hàng. Danh sách <strong>đơn đặt của tôi</strong> sẽ có ở lát S4.
    </v-card-text>
    <v-card-actions>
      <v-btn color="primary" variant="tonal" prepend-icon="mdi-magnify" to="/">Tìm dịch vụ</v-btn>
    </v-card-actions>
  </v-card>
</template>
