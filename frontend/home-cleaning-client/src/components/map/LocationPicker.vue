<script setup>
import { defineAsyncComponent, ref } from 'vue'
import { currentPosition, inHanoi } from '../../utils/geo'

// Ghim mot vi tri tren ban do, khong bat buoc (D57). Dung o dat lich va ho so nhan vien.
const MapBox = defineAsyncComponent(() => import('./MapBox.vue'))

defineProps({
  focus: { type: Object, default: null },
  label: { type: String, required: true },
  errorMessages: { type: [String, Array], default: () => [] },
})
const pin = defineModel({ type: Object, default: null })

const locating = ref(false)
const error = ref('')

async function useCurrent() {
  locating.value = true
  error.value = ''
  try {
    const p = await currentPosition()
    if (inHanoi(p)) pin.value = p
    else error.value = 'Vị trí hiện tại của bạn nằm ngoài Hà Nội. Hãy bấm vào bản đồ để ghim.'
  } catch (e) {
    error.value = e.message
  } finally {
    locating.value = false
  }
}
</script>

<template>
  <div>
    <MapBox :pin="pin" editable :focus="focus" :label="label" @update:pin="pin = $event; error = ''" />
    <div class="d-flex flex-wrap ga-2 mt-2">
      <v-btn size="small" variant="tonal" color="primary" prepend-icon="mdi-crosshairs-gps" :loading="locating" @click="useCurrent">
        Dùng vị trí hiện tại
      </v-btn>
      <v-btn v-if="pin" size="small" variant="text" prepend-icon="mdi-close" @click="pin = null">Bỏ ghim</v-btn>
    </div>
    <v-messages :active="!!error || !!errorMessages.length" :messages="error || errorMessages" color="error" class="mt-1" />
  </div>
</template>
