<script setup>
import AppSnackbar from './components/common/AppSnackbar.vue'
</script>

<template>
  <!-- Layout (thanh tren, menu) do tung route chon: PublicLayout hoac RoleLayout -->
  <v-app>
    <router-view />
    <AppSnackbar />
  </v-app>
</template>
