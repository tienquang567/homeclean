<script setup>
import { computed } from 'vue'
import { useNotifyStore } from '../../stores/notify'

const notify = useNotifyStore()
const ICONS = {
  success: { icon: 'mdi-check-circle-outline', color: '#34D399' },
  error: { icon: 'mdi-close-circle-outline', color: '#F87171' },
  info: { icon: 'mdi-information-outline', color: '#5EEAD4' },
}
const icon = computed(() => ICONS[notify.color] ?? ICONS.info)
</script>

<template>
  <v-snackbar v-model="notify.visible" color="ink" rounded="lg" timeout="3500" location="bottom right">
    <div class="d-flex align-center ga-3">
      <v-icon :icon="icon.icon" :color="icon.color" size="20" />
      <span>{{ notify.text }}</span>
    </div>
    <template #actions>
      <v-btn variant="text" icon="mdi-close" aria-label="Đóng thông báo" @click="notify.visible = false" />
    </template>
  </v-snackbar>
</template>
