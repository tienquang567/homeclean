<script setup>
import { onMounted, ref } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { listMyBookings } from '../../services/bookingApi'
import { getErrorMessage } from '../../utils/apiError'
import BookingCard from '../../components/common/BookingCard.vue'

// Trang cua khach: loi tat dat dich vu + 3 don gan nhat
const auth = useAuthStore()

const recent = ref([])
const pendingCount = ref(0)
const loading = ref(true)
const error = ref('')

onMounted(async () => {
  try {
    const [latest, pending] = await Promise.all([
      listMyBookings({ page: 1, pageSize: 3 }),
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
  <h1 class="text-h5 mb-5">Xin chào, {{ auth.user?.fullName }}</h1>

  <div class="tiles mb-8">
    <v-card class="cta pa-5" color="primary-soft">
      <div>
        <h2 class="text-h6 mb-1">Cần dọn nhà?</h2>
        <p class="text-body-2 mb-0">Chọn dịch vụ, giờ làm và địa chỉ. Bạn không cần tự tìm nhân viên.</p>
      </div>
      <v-btn color="primary" variant="flat" prepend-icon="mdi-broom" :to="{ name: 'services' }">Đặt dịch vụ</v-btn>
    </v-card>
    <v-card
      class="d-flex align-center ga-4 pa-5"
      :to="{ name: 'customer-bookings', query: pendingCount ? { status: 'Pending' } : {} }"
    >
      <v-avatar color="warning" variant="tonal" rounded="lg" size="44"><v-icon icon="mdi-account-search-outline" /></v-avatar>
      <div>
        <div class="text-h6">{{ loading || error ? '—' : pendingCount }} đơn</div>
        <div class="text-body-2 text-medium-emphasis">đang tìm nhân viên</div>
      </div>
      <v-spacer />
      <v-icon icon="mdi-chevron-right" class="text-medium-emphasis" />
    </v-card>
  </div>

  <div class="d-flex align-center mb-3">
    <h2 class="text-h6">Đơn gần đây</h2>
    <v-spacer />
    <v-btn v-if="recent.length" variant="text" color="primary" size="small" append-icon="mdi-arrow-right" :to="{ name: 'customer-bookings' }">
      Xem tất cả
    </v-btn>
  </div>
  <v-progress-linear v-if="loading" indeterminate color="primary" />
  <v-alert v-else-if="error" type="error" variant="tonal">{{ error }}</v-alert>
  <v-card v-else-if="!recent.length" class="text-center pa-10">
    <v-icon icon="mdi-clipboard-text-outline" size="40" color="primary" />
    <p class="mt-3 mb-4">Bạn chưa có đơn nào.</p>
    <v-btn color="primary" variant="tonal" :to="{ name: 'services' }">Đặt dịch vụ đầu tiên</v-btn>
  </v-card>
  <div v-else class="d-flex flex-column ga-4">
    <BookingCard v-for="b in recent" :key="b.id" :booking="b" />
  </div>
</template>

<style scoped>
.tiles {
  display: grid;
  gap: 16px;
}
.cta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}
@media (min-width: 960px) {
  .tiles {
    grid-template-columns: 2fr 1fr;
  }
  .cta {
    flex-wrap: nowrap;
  }
}
</style>
