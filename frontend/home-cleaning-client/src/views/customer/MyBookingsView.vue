<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import BookingCard from '../../components/common/BookingCard.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { listMyBookings } from '../../services/bookingApi'
import { getErrorMessage } from '../../utils/apiError'

// Don cua toi (BK-02, D41): loc theo trang thai, moi nhat truoc. Tab luu tren URL (?status=) de F5 khong mat.
// Hien dang the (D54) de doc duoc tren dien thoai.
const route = useRoute()
const router = useRouter()

const PAGE_SIZE = 10
const TABS = [
  { value: 'All', title: 'Tất cả' },
  { value: 'Pending', title: 'Đang tìm nhân viên' },
  { value: 'Confirmed', title: 'Đã có nhân viên' },
  { value: 'InProgress', title: 'Đang làm' },
  { value: 'Completed', title: 'Hoàn thành' },
  { value: 'Cancelled', title: 'Đã huỷ' },
  { value: 'Expired', title: 'Hết hạn' },
]

const validTab = (v) => (TABS.some((t) => t.value === v) ? v : 'All')
const tab = ref(validTab(route.query.status))
const page = ref(1)
const items = ref([])
const total = ref(0)
const loading = ref(true)
const error = ref('')
const pageCount = computed(() => Math.ceil(total.value / PAGE_SIZE))

let seq = 0 // doi tab nhanh: chi nhan ket qua cua lan goi cuoi
async function load() {
  const current = ++seq
  loading.value = true
  error.value = ''
  try {
    const result = await listMyBookings({
      page: page.value,
      pageSize: PAGE_SIZE,
      status: tab.value === 'All' ? null : tab.value,
    })
    if (current !== seq) return
    items.value = result.items
    total.value = result.total
  } catch (e) {
    if (current !== seq) return
    items.value = []
    total.value = 0
    error.value = getErrorMessage(e)
  } finally {
    if (current === seq) loading.value = false
  }
}
load()

watch(tab, (value) => {
  router.replace({ query: value === 'All' ? {} : { status: value } })
  if (page.value !== 1) page.value = 1
  else load()
})
watch(page, () => {
  load()
  window.scrollTo({ top: 0 })
})
// Bam lai "Đơn của tôi" tren thanh tren khi dang loc -> URL het ?status= thi tab ve "Tất cả"
watch(() => route.query.status, (value) => {
  if (route.name === 'customer-bookings') tab.value = validTab(value)
})
</script>

<template>
  <div class="d-flex align-center flex-wrap ga-3 mb-5">
    <div>
      <h1 class="text-h5">Đơn của tôi</h1>
      <p class="text-body-2 text-medium-emphasis mt-1 mb-0">Theo dõi trạng thái, nhân viên nhận đơn và đánh giá sau khi xong việc.</p>
    </div>
    <v-spacer />
    <v-btn color="primary" variant="flat" prepend-icon="mdi-plus" :to="{ name: 'services' }">Đặt dịch vụ mới</v-btn>
  </div>

  <StatusTabs v-model="tab" :items="TABS" class="mb-5" />

  <v-progress-linear v-if="loading" indeterminate color="primary" class="mb-4" />

  <v-alert v-if="error" type="error" variant="tonal">
    {{ error }}
    <template #append><v-btn variant="text" size="small" @click="load">Thử lại</v-btn></template>
  </v-alert>

  <v-card v-else-if="!loading && !items.length" class="text-center pa-10">
    <v-icon icon="mdi-clipboard-text-outline" size="40" color="primary" />
    <p class="font-weight-bold mt-3 mb-1">{{ tab === 'All' ? 'Bạn chưa có đơn nào' : 'Không có đơn nào ở mục này' }}</p>
    <p class="text-body-2 text-medium-emphasis mb-4">Chọn dịch vụ và giờ làm, nhân viên trong khu vực của bạn sẽ nhận đơn.</p>
    <v-btn color="primary" variant="tonal" :to="{ name: 'services' }">Xem dịch vụ</v-btn>
  </v-card>

  <div v-else class="d-flex flex-column ga-4" :class="{ 'is-loading': loading }">
    <BookingCard v-for="b in items" :key="b.id" :booking="b" />
  </div>

  <v-pagination
    v-if="pageCount > 1"
    v-model="page"
    :length="pageCount"
    :total-visible="5"
    density="comfortable"
    active-color="primary"
    class="mt-6"
  />
</template>

<style scoped>
.is-loading {
  opacity: 0.6;
}
</style>
