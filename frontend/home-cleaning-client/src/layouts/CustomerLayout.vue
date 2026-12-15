<script setup>
import AppHeader from '../components/common/AppHeader.vue'

// Layout cua khach (D54): cung thanh tren voi trang cong khai, noi dung nam trong khung giua
</script>

<template>
  <AppHeader />
  <v-main>
    <v-container class="py-6 py-md-8" style="max-width: 1200px">
      <router-view />
    </v-container>
  </v-main>
</template>
