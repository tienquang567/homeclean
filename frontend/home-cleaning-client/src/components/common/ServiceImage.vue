<script setup>
// Anh dich vu (D39). Chua co anh hoac anh loi -> o mau nhat voi bieu tuong.
import { ref, watch } from 'vue'

const props = defineProps({
  src: { type: String, default: null },
  alt: { type: String, default: '' },
  width: { type: [Number, String], default: undefined },
  height: { type: [Number, String], default: 160 },
  rounded: { type: Boolean, default: false },
})

const failed = ref(false)
watch(() => props.src, () => { failed.value = false })
</script>

<template>
  <v-img
    v-if="src && !failed"
    :src="src"
    :alt="alt"
    :width="width"
    :height="height"
    :rounded="rounded"
    cover
    @error="failed = true"
  />
  <v-sheet
    v-else
    :width="width"
    :height="height"
    :rounded="rounded"
    color="blue-lighten-5"
    class="d-flex align-center justify-center"
    role="img"
    :aria-label="alt ? `${alt} (chưa có ảnh)` : 'Chưa có ảnh'"
  >
    <v-icon icon="mdi-broom" color="primary" :size="Number(height) > 80 ? 48 : 20" />
  </v-sheet>
</template>
