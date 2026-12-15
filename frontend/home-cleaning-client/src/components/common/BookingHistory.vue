<script setup>
import { computed } from 'vue'
import { actorText, bookingStatus, formatDateTime } from '../../utils/labels'

// Lich su trang thai don (dung chung cho khach va nhan vien). viewer = 'Customer' | 'Worker' de ghi "Bạn" dung nguoi.
const props = defineProps({
  history: { type: Array, default: () => [] },
  viewer: { type: String, default: 'Customer' },
  statusText: { type: Function, default: null },
})

// Nhan vien A bo nhan roi B nhan: cac buoc truoc lan nhan cuoi co the cua A -> B khong duoc thay la "Bạn"
const lastAccept = computed(() => props.history.findLastIndex((h) => h.newStatus === 'Confirmed'))

function who(role, index) {
  if (role === 'Worker' && props.viewer === 'Worker' && index < lastAccept.value) return 'Nhân viên'
  if (role && role === props.viewer) return 'Bạn'
  if (role === 'Customer') return 'Khách'
  return actorText(role)
}
</script>

<template>
  <v-timeline side="end" density="compact" align="start" truncate-line="both">
    <v-timeline-item v-for="(h, i) in history" :key="i" :dot-color="bookingStatus(h.newStatus).color" size="small">
      <div class="font-weight-medium">{{ (statusText ?? bookingStatus)(h.newStatus).text }}</div>
      <div class="text-caption text-medium-emphasis">{{ formatDateTime(h.createdAt) }} · {{ who(h.changedByRole, i) }}</div>
      <div v-if="h.note" class="text-body-2">{{ h.note }}</div>
    </v-timeline-item>
  </v-timeline>
</template>
