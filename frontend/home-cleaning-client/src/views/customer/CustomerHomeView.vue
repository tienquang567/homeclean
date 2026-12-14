<script setup>
import { onMounted, ref } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { listMyBookings } from '../../services/bookingApi'
import { getErrorMessage } from '../../utils/apiError'
import { bookingStatus, formatMoney, formatSchedule } from '../../utils/labels'

// Trang cua khach: loi tat dat dich vu + 5 don gan nhat
const auth = useAuthStore()

const recent = ref([])
const pendingCount = ref(0)
const loading = ref(true)
const error = ref('')

onMounted(async () => {
  try {
    const [latest, pending] = await Promise.all([
      listMyBookings({ page: 1, pageSize: 5 }),
      listMyBookings({ page: 1, pageSize: 1, status: 'Pending' }),
    ])
    recent.value = latest.items
    pendingCount.value = pending.total
  } catch (e) {
    error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h1 class="text-h5 mb-4">Xin chào, {{ auth.user?.fullName }}</h1>

  <v-row class="mb-2">
    <v-col cols="12" sm="6">
      <v-card color="primary" variant="tonal" :to="{ name: 'services' }">
        <v-card-item prepend-icon="mdi-broom">
          <v-card-title>Đặt dịch vụ</v-card-title>
          <v-card-subtitle>Chọn dịch vụ, giờ làm và địa chỉ, không cần chọn nhân viên</v-card-subtitle>
        </v-card-item>
      </v-card>
    </v-col>
    <v-col cols="12" sm="6">
      <v-card variant="tonal" :to="{ name: 'customer-bookings', query: pendingCount ? { status: 'Pending' } : {} }">
        <v-card-item prepend-icon="mdi-account-search-outline">
          <v-card-title>{{ pendingCount }} đơn đang tìm nhân viên</v-card-title>
          <v-card-subtitle>Xem đơn của tôi</v-card-subtitle>
        </v-card-item>
      </v-card>
    </v-col>
  </v-row>

  <v-card>
    <v-card-title class="d-flex align-center">
      Đơn gần đây
      <v-spacer />
      <v-btn variant="text" size="small" :to="{ name: 'customer-bookings' }">Xem tất cả</v-btn>
    </v-card-title>
    <v-divider />
    <v-progress-linear v-if="loading" indeterminate color="primary" />
    <v-alert v-else-if="error" type="error" variant="tonal" density="compact" class="ma-4">{{ error }}</v-alert>
    <v-card-text v-else-if="!recent.length" class="text-center text-medium-emphasis py-8">
      Bạn chưa có đơn nào.
      <div class="mt-3"><v-btn color="primary" :to="{ name: 'services' }">Đặt dịch vụ đầu tiên</v-btn></div>
    </v-card-text>
    <v-list v-else lines="two">
      <v-list-item
        v-for="b in recent"
        :key="b.id"
        :to="{ name: 'customer-booking-detail', params: { id: b.id } }"
        :title="`${b.serviceName} · ${formatMoney(b.totalPrice)}`"
        :subtitle="`${b.bookingCode} · ${formatSchedule(b.scheduledStart, b.scheduledEnd)}`"
      >
        <template #append>
          <v-chip :color="bookingStatus(b.status).color" variant="tonal" size="small">{{ bookingStatus(b.status).text }}</v-chip>
        </template>
      </v-list-item>
    </v-list>
  </v-card>
</template>
