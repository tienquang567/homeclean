<script setup>
import { computed, onMounted, ref } from 'vue'
import BookingCard from '../../components/common/BookingCard.vue'
import { listAdminBookings } from '../../services/adminBookingApi'
import { listServices } from '../../services/adminCatalogApi'
import { listWorkers } from '../../services/adminWorkerApi'
import { getAdminWallet } from '../../services/walletApi'
import { getErrorMessage } from '../../utils/apiError'

// Tong quan cua Admin (D54): viec can xu ly + don moi nhat. Chi dung "total" cua cac API danh sach san co,
// khong phai trang thong ke AD-02.
const counts = ref({ workers: null, pending: null, inProgress: null, services: null })
const recent = ref([])
const wallet = ref(null) // viec tien nong can xu ly (D56)
const loading = ref(true)
const error = ref('')

// O so lieu nao loi thi hien "—", khong lam hong ca trang
const count = (key, request) => request.then((r) => { counts.value[key] = r.total }).catch(() => {})

onMounted(async () => {
  count('workers', listWorkers({ page: 1, pageSize: 1, status: 'Pending' }))
  count('pending', listAdminBookings({ page: 1, pageSize: 1, status: 'Pending' }))
  count('inProgress', listAdminBookings({ page: 1, pageSize: 1, status: 'InProgress' }))
  count('services', listServices({ page: 1, pageSize: 1, isActive: true }))
  getAdminWallet().then((w) => { wallet.value = w }).catch(() => {})
  try {
    recent.value = (await listAdminBookings({ page: 1, pageSize: 5 })).items
  } catch (e) {
    error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
})

const tiles = computed(() => [
  { label: 'Nhân viên chờ duyệt', value: counts.value.workers, hint: 'Xem và duyệt hồ sơ', to: { name: 'admin-workers' }, alert: counts.value.workers > 0 },
  { label: 'Đơn đang tìm nhân viên', value: counts.value.pending, hint: 'Chưa có ai nhận', to: { name: 'admin-bookings', query: { status: 'Pending' } } },
  { label: 'Đơn đang làm', value: counts.value.inProgress, hint: 'Nhân viên đang ở nhà khách', to: { name: 'admin-bookings', query: { status: 'InProgress' } } },
  { label: 'Dịch vụ đang bán', value: counts.value.services, hint: 'Sửa giá, ảnh, bật hoặc tắt', to: { name: 'admin-services' } },
])
</script>

<template>
  <h1 class="text-h5">Tổng quan</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">Những việc cần xử lý và các đơn mới đặt.</p>

  <v-alert v-if="wallet?.pendingRequests || wallet?.pendingTransfers" type="warning" variant="tonal" class="mb-5">
    Chờ bạn xử lý: {{ wallet.pendingRequests }} yêu cầu nạp/rút, {{ wallet.pendingTransfers }} đơn chuyển khoản cần xác nhận.
    <template #append><v-btn variant="text" :to="{ name: 'admin-wallet' }">Xem</v-btn></template>
  </v-alert>

  <div class="tiles mb-8">
    <v-card v-for="t in tiles" :key="t.label" :to="t.to" class="pa-4" data-testid="tile">
      <div class="text-body-2 text-medium-emphasis">{{ t.label }}</div>
      <div class="text-h5 my-1" :class="{ 'text-warning': t.alert }" data-testid="tile-value">{{ t.value ?? '—' }}</div>
      <div class="text-caption text-medium-emphasis">{{ t.hint }}</div>
    </v-card>
  </div>

  <div class="d-flex align-center mb-3">
    <h2 class="text-h6">Đơn mới đặt</h2>
    <v-spacer />
    <v-btn variant="text" color="primary" size="small" append-icon="mdi-arrow-right" :to="{ name: 'admin-bookings' }">Xem tất cả</v-btn>
  </div>
  <v-progress-linear v-if="loading" indeterminate color="primary" />
  <v-alert v-else-if="error" type="error" variant="tonal">{{ error }}</v-alert>
  <v-card v-else-if="!recent.length" class="text-center text-medium-emphasis pa-10">Chưa có đơn nào.</v-card>
  <div v-else class="d-flex flex-column ga-4">
    <BookingCard v-for="b in recent" :key="b.id" :booking="b" viewer="Admin" />
  </div>
</template>

<style scoped>
.tiles {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}
@media (min-width: 960px) {
  .tiles {
    grid-template-columns: repeat(4, minmax(0, 1fr));
    gap: 16px;
  }
}
</style>
