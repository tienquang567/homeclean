<script setup>
import AppFooter from '../components/common/AppFooter.vue'
import AppHeader from '../components/common/AppHeader.vue'

// Layout cho trang cong khai (trang chu, dich vu)
</script>

<template>
  <AppHeader />
  <v-main>
    <div class="page">
      <div class="flex-grow-1"><router-view /></div>
      <AppFooter />
    </div>
  </v-main>
</template>

<style scoped>
/* Trang ngan: chan trang van nam sat day man hinh */
.page {
  display: flex;
  flex-direction: column;
  min-height: calc(100vh - 64px);
}
</style>
