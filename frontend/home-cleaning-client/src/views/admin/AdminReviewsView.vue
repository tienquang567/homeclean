<script setup>
import { ref, watch } from 'vue'
import DataTable from '../../components/common/DataTable.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { useNotifyStore } from '../../stores/notify'
import { listReviews, setReviewVisibility } from '../../services/adminReviewApi'
import { getErrorMessage } from '../../utils/apiError'
import { formatDateTime } from '../../utils/labels'

// Admin xem va an/hien danh gia (RV-03, D49). An/hien lam diem cua nhan vien tinh lai ngay.
const notify = useNotifyStore()

const TABS = [
  { value: 'All', title: 'Tất cả' },
  { value: 'Visible', title: 'Đang hiện' },
  { value: 'Hidden', title: 'Đã ẩn' },
]
const RATINGS = [
  { title: 'Mọi số sao', value: null },
  ...[5, 4, 3, 2, 1].map((n) => ({ title: `${n} sao`, value: n })),
]
const headers = [
  { title: 'Số sao', key: 'rating', width: 130 },
  { title: 'Nhận xét', key: 'comment' },
  { title: 'Đơn', key: 'bookingCode' },
  { title: 'Khách → Nhân viên', key: 'people' },
  { title: 'Ngày', key: 'createdAt' },
  { title: 'Hiện', key: 'isVisible', align: 'end' },
]

const tab = ref('All')
const rating = ref(null)
const page = ref(1)
const pageSize = ref(20)
const items = ref([])
const total = ref(0)
const loading = ref(false)
const listError = ref('')
const savingId = ref(null)

async function load() {
  loading.value = true
  listError.value = ''
  try {
    const result = await listReviews({
      page: page.value,
      pageSize: pageSize.value,
      isVisible: tab.value === 'All' ? null : tab.value === 'Visible',
      rating: rating.value,
    })
    items.value = result.items
    total.value = result.total
  } catch (e) {
    listError.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

// Doi bo loc -> ve trang 1. Neu da o trang 1 thi tu tai lai (bang khong phat "load").
function reloadFromFirstPage() {
  if (page.value !== 1) page.value = 1
  else load()
}
watch([tab, rating], reloadFromFirstPage)

async function toggle(item, isVisible) {
  savingId.value = item.id
  try {
    const updated = await setReviewVisibility(item.id, isVisible)
    Object.assign(item, updated)
    notify.success(isVisible
      ? 'Đã hiện lại đánh giá. Điểm của nhân viên đã được tính lại.'
      : 'Đã ẩn đánh giá. Điểm của nhân viên đã được tính lại.')
    // Dang loc theo hien/an -> dong nay khong con thuoc tab hien tai
    if (tab.value !== 'All') load()
  } catch (e) {
    notify.error(getErrorMessage(e))
    load()
  } finally {
    savingId.value = null
  }
}
</script>

<template>
  <h1 class="text-h5">Đánh giá</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">Ẩn những đánh giá không phù hợp. Điểm của nhân viên được tính lại ngay.</p>

  <StatusTabs v-model="tab" :items="TABS" class="mb-4" />

  <v-card>
    <v-card-text>
      <div class="filters">
        <v-select v-model="rating" :items="RATINGS" label="Số sao" density="compact" hide-details max-width="220" />
      </div>
      <v-alert v-if="listError" type="error" variant="tonal" density="compact" class="mb-4">{{ listError }}</v-alert>

      <DataTable
        v-model:page="page"
        v-model:page-size="pageSize"
        :headers="headers"
        :items="items"
        :total="total"
        :loading="loading"
        no-data-text="Chưa có đánh giá nào"
        @load="load"
      >
        <template #[`item.rating`]="{ item }">
          <v-rating :model-value="item.rating" readonly density="compact" size="x-small" color="amber" />
        </template>
        <template #[`item.comment`]="{ item }">
          <span v-if="item.comment" :class="{ 'text-medium-emphasis': !item.isVisible }" style="white-space: pre-line">{{ item.comment }}</span>
          <span v-else class="text-medium-emphasis">(Không có nhận xét)</span>
        </template>
        <template #[`item.bookingCode`]="{ item }">
          <div>{{ item.bookingCode }}</div>
          <div class="text-caption text-medium-emphasis">{{ item.serviceName }}</div>
        </template>
        <template #[`item.people`]="{ item }">
          <div>{{ item.customerName }}</div>
          <div class="text-caption text-medium-emphasis">→ {{ item.workerName ?? '—' }}</div>
        </template>
        <template #[`item.createdAt`]="{ item }">{{ formatDateTime(item.createdAt) }}</template>
        <template #[`item.isVisible`]="{ item }">
          <v-switch
            :model-value="item.isVisible"
            :loading="savingId === item.id"
            :disabled="savingId !== null"
            color="success"
            density="compact"
            hide-details
            inset
            class="d-inline-flex"
            :aria-label="item.isVisible ? 'Ẩn đánh giá' : 'Hiện đánh giá'"
            @update:model-value="(v) => toggle(item, v)"
          />
        </template>
      </DataTable>
    </v-card-text>
  </v-card>
</template>
