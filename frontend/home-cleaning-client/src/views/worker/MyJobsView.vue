<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import BookingCard from '../../components/common/BookingCard.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { listMyJobs } from '../../services/workerJobApi'
import { getErrorMessage } from '../../utils/apiError'

// Viec cua toi (WK-05, D45). Tab luu tren URL (?status=). Sap lam / dang lam: gan nhat truoc.
// Hien dang the (D54) de doc duoc tren dien thoai.
const route = useRoute()
const router = useRouter()

const PAGE_SIZE = 10
const TABS = [
  { value: 'Confirmed', title: 'Sắp làm' },
  { value: 'InProgress', title: 'Đang làm' },
  { value: 'Completed', title: 'Hoàn thành' },
  { value: 'Cancelled', title: 'Đã huỷ' },
  { value: 'All', title: 'Tất cả' },
]

const validTab = (v) => (TABS.some((t) => t.value === v) ? v : 'Confirmed')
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
    const result = await listMyJobs({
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
  router.replace({ query: value === 'Confirmed' ? {} : { status: value } })
  if (page.value !== 1) page.value = 1
  else load()
})
watch(page, () => {
  load()
  window.scrollTo({ top: 0 })
})
// Bam lai "Việc của tôi" o menu khi dang loc -> URL het ?status= thi tab ve "Sắp làm"
watch(() => route.query.status, (value) => {
  if (route.name === 'worker-my-jobs') tab.value = validTab(value)
})
</script>

<template>
  <div class="d-flex align-center flex-wrap ga-3 mb-5">
    <div>
      <h1 class="text-h5">Việc của tôi</h1>
      <p class="text-body-2 text-medium-emphasis mt-1 mb-0">Mở từng việc để xem địa chỉ, gọi khách, bắt đầu, hoàn thành và ghi nhận thu tiền.</p>
    </div>
    <v-spacer />
    <v-btn color="primary" variant="flat" prepend-icon="mdi-briefcase-search-outline" :to="{ name: 'worker-jobs' }">Tìm việc mới</v-btn>
  </div>

  <StatusTabs v-model="tab" :items="TABS" class="mb-5" />

  <v-progress-linear v-if="loading" indeterminate color="primary" class="mb-4" />

  <v-alert v-if="error" type="error" variant="tonal">
    {{ error }}
    <template #append><v-btn variant="text" size="small" @click="load">Thử lại</v-btn></template>
  </v-alert>

  <v-card v-else-if="!loading && !items.length" class="text-center pa-10">
    <v-icon icon="mdi-calendar-check-outline" size="40" color="primary" />
    <p class="font-weight-bold mt-3 mb-1">{{ tab === 'All' ? 'Bạn chưa nhận việc nào' : 'Không có việc nào ở mục này' }}</p>
    <p class="text-body-2 text-medium-emphasis mb-4">Vào "Việc mới" để xem các đơn đang chờ trong khu vực của bạn.</p>
    <v-btn color="primary" variant="tonal" :to="{ name: 'worker-jobs' }">Xem việc mới</v-btn>
  </v-card>

  <div v-else class="d-flex flex-column ga-4" :class="{ 'is-loading': loading }">
    <BookingCard v-for="b in items" :key="b.id" :booking="b" viewer="Worker" />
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
