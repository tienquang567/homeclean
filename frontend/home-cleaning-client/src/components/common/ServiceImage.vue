<script setup>
// Anh dich vu (D39). Chua co anh hoac anh loi -> anh minh hoa theo danh muc (neu truyen categoryId) -> bieu tuong.
import { computed, ref, watch } from 'vue'
import { categoryImage } from '../../utils/serviceImages'

const props = defineProps({
  src: { type: String, default: null },
  alt: { type: String, default: '' },
  categoryId: { type: Number, default: null },
  width: { type: [Number, String], default: undefined },
  height: { type: [Number, String], default: 160 },
  rounded: { type: [Boolean, String], default: false },
})

const failed = ref(false)
watch(() => props.src, () => { failed.value = false })
const url = computed(() => (props.src && !failed.value ? props.src : categoryImage(props.categoryId)))
</script>

<template>
  <v-img
    v-if="url"
    :src="url"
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
    color="primary-soft"
    class="d-flex align-center justify-center"
    role="img"
    :aria-label="alt ? `${alt} (chưa có ảnh)` : 'Chưa có ảnh'"
  >
    <v-icon icon="mdi-broom" color="primary" :size="Number(height) > 80 ? 48 : 20" />
  </v-sheet>
</template>
