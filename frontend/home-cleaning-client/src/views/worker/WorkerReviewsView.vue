<script setup>
import { onMounted, ref, watch } from 'vue'
import { getMyWorkerProfile } from '../../services/workerApi'
import { listMyReviews } from '../../services/workerJobApi'
import { getErrorMessage } from '../../utils/apiError'
import { formatDateTime } from '../../utils/labels'

// Nhan vien xem danh gia cua khach ve minh (RV-02, D49): chi danh gia dang hien, khong co ten khach.
const PAGE_SIZE = 10

const summary = ref(null) // ho so nhan vien: { avgRating, reviewCount, completedCount, ... }
const items = ref([])
const total = ref(0)
const page = ref(1)
const loading = ref(false)
const error = ref('')

async function load() {
  loading.value = true
  error.value = ''
  try {
    const result = await listMyReviews({ page: page.value, pageSize: PAGE_SIZE })
    items.value = result.items
    total.value = result.total
  } catch (e) {
    error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

onMounted(async () => {
  load()
  try {
    summary.value = await getMyWorkerProfile()
  } catch {
    summary.value = null // khong co tom tat thi van hien danh sach
  }
})
watch(page, load)
</script>

<template>
  <h1 class="text-h5 mb-4">Đánh giá của tôi</h1>

  <v-card v-if="summary" class="mb-5">
    <v-card-text class="d-flex align-center flex-wrap ga-4">
      <div class="text-h3">{{ summary.reviewCount ? summary.avgRating.toFixed(1) : '—' }}</div>
      <div>
        <v-rating :model-value="summary.avgRating" readonly half-increments density="compact" color="amber" />
        <div class="text-body-2 text-medium-emphasis">
          {{ summary.reviewCount }} đánh giá · {{ summary.completedCount }} việc đã hoàn thành
        </div>
      </div>
    </v-card-text>
  </v-card>

  <v-alert v-if="error" type="error" variant="tonal" class="mb-4">
    {{ error }}
    <template #append><v-btn variant="text" @click="load">Thử lại</v-btn></template>
  </v-alert>

  <v-progress-linear v-if="loading" indeterminate color="primary" class="mb-2" />

  <v-card v-if="!loading && !error && !items.length" class="text-center pa-10">
    <v-icon icon="mdi-star-outline" size="40" color="primary" />
    <p class="mt-3 mb-0">Chưa có đánh giá nào. Hoàn thành việc tốt để nhận đánh giá từ khách nhé!</p>
  </v-card>

  <v-card v-for="r in items" :key="r.id" class="mb-3" data-testid="review-item">
    <v-card-text>
      <div class="d-flex align-center flex-wrap ga-2">
        <v-rating :model-value="r.rating" readonly density="compact" size="small" color="amber" />
        <v-spacer />
        <span class="text-caption text-medium-emphasis">{{ formatDateTime(r.createdAt) }}</span>
      </div>
      <div v-if="r.comment" class="text-body-1 mt-2" style="white-space: pre-line; overflow-wrap: anywhere">{{ r.comment }}</div>
      <div v-else class="mt-2 text-medium-emphasis">(Khách không viết nhận xét)</div>
      <div class="text-caption mt-2">
        <router-link class="text-primary font-weight-bold text-decoration-none" :to="{ name: 'worker-my-job-detail', params: { id: r.bookingId } }">{{ r.bookingCode }}</router-link>
        · {{ r.serviceName }}
      </div>
    </v-card-text>
  </v-card>

  <v-pagination
    v-if="total > PAGE_SIZE" v-model="page" :length="Math.ceil(total / PAGE_SIZE)" :total-visible="5"
    density="comfortable" active-color="primary" class="mt-6"
  />
</template>
