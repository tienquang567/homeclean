<script setup>
// Mot dong "nhan - noi dung" trong trang chi tiet (D54). Noi dung dai tu xuong dong, khong bi cat.
defineProps({
  icon: { type: String, required: true },
  label: { type: String, required: true },
})
</script>

<template>
  <div class="info-row">
    <v-icon :icon="icon" size="20" class="text-medium-emphasis" />
    <div class="label text-body-2 text-medium-emphasis">{{ label }}</div>
    <div class="value text-body-2"><slot /></div>
  </div>
</template>

<style scoped>
.info-row {
  display: grid;
  grid-template-columns: 20px 120px minmax(0, 1fr);
  gap: 0 12px;
  padding: 10px 0;
}
.info-row + .info-row {
  border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
}
.value {
  font-weight: 500;
  white-space: pre-line;
  overflow-wrap: anywhere;
}
@media (max-width: 599px) {
  .info-row {
    grid-template-columns: 20px minmax(0, 1fr);
  }
  .value {
    grid-column: 2;
  }
}
</style>
