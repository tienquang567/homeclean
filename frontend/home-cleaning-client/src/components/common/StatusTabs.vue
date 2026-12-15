<script setup>
// Thanh loc dang "nut gat" (D54): nen xam, muc dang chon nen trang. Man hinh hep thi vuot ngang.
defineProps({
  items: { type: Array, required: true }, // [{ value, title }]
})
const model = defineModel({ type: String, required: true })
</script>

<template>
  <v-tabs v-model="model" class="status-tabs" height="36" hide-slider>
    <v-tab v-for="t in items" :key="t.value" :value="t.value" :ripple="false">{{ t.title }}</v-tab>
  </v-tabs>
</template>

<style scoped>
.status-tabs {
  width: fit-content;
  max-width: 100%;
  padding: 4px;
  border-radius: 10px;
  background: #f1f5f9;
  height: 44px !important;
}
.status-tabs :deep(.v-tab.v-btn) {
  min-width: 0;
  padding: 0 14px;
  border-radius: 7px;
  font-size: 0.8125rem;
  color: rgb(var(--v-theme-secondary));
}
.status-tabs :deep(.v-tab.v-tab--selected) {
  background: #fff;
  color: rgb(var(--v-theme-primary));
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.12);
}
</style>
