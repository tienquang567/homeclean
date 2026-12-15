<script setup>
import { computed, onMounted, ref } from 'vue'
import { useAuthStore } from '../../stores/auth'
import BookingCard from '../../components/common/BookingCard.vue'
import { getMyWorkerProfile } from '../../services/workerApi'
import { listJobs, listMyJobs } from '../../services/workerJobApi'

const auth = useAuthStore()

// Trang thai duyet ho so nhan vien: Pending / Approved / Rejected / Suspended (D29, D33)
const STATUS_INFO = {
  Pending: {
    type: 'info',
    title: 'Hồ sơ đang chờ duyệt',
    text: 'Hãy hoàn thiện hồ sơ (giới thiệu + khu vực làm việc) để quản trị viên duyệt. Trong lúc chờ, bạn chưa thể nhận việc.',
  },
  Rejected: {
    type: 'error',
    title: 'Hồ sơ bị từ chối',
    text: 'Vui lòng cập nhật hồ sơ theo góp ý của quản trị viên rồi gửi lại.',
  },
  Suspended: {
    type: 'warning',
    title: 'Tài khoản nhân viên đang bị tạm ngưng',
    text: 'Bạn không thể nhận việc mới. Việc đã nhận vẫn giữ nguyên, hãy làm nốt. Vui lòng liên hệ quản trị viên.',
  },
}

const approval = computed(() => auth.user?.workerApprovalStatus)
const info = computed(() => STATUS_INFO[approval.value])
const canSeeJobs = computed(() => ['Approved', 'Suspended'].includes(approval.value))

// Viec dang lam + sap lam gan nhat (Pending/Rejected khong co viec nen khong goi)
const inProgress = ref([])
const upcoming = ref([])
const upcomingTotal = ref(0)
const newJobs = ref(null) // so viec moi; null = khong xem duoc
const profile = ref(null)
const loading = ref(true)
const error = ref(false)

onMounted(async () => {
  // Lay trang thai moi nhat (Admin co the vua duyet)
  await auth.refreshMe().catch(() => {})
  if (!canSeeJobs.value) return
  getMyWorkerProfile().then((p) => { profile.value = p }).catch(() => {})
  if (approval.value === 'Approved') listJobs({ pageSize: 1 }).then((r) => { newJobs.value = r.total }).catch(() => {})
  try {
    const [a, b] = await Promise.all([
      listMyJobs({ pageSize: 5, status: 'InProgress' }),
      listMyJobs({ pageSize: 5, status: 'Confirmed' }),
    ])
    inProgress.value = a.items
    upcoming.value = b.items
    upcomingTotal.value = b.total
  } catch {
    error.value = true
  } finally {
    loading.value = false
  }
})

const shown = computed(() => [...inProgress.value, ...upcoming.value].slice(0, 5))

const tiles = computed(() => [
  { label: 'Việc mới trong khu vực', value: newJobs.value ?? '—', hint: 'Ai nhận trước thì được việc', to: { name: 'worker-jobs' }, highlight: newJobs.value > 0 },
  { label: 'Việc sắp làm', value: loading.value || error.value ? '—' : upcomingTotal.value, hint: 'Đã nhận, chờ tới giờ hẹn', to: { name: 'worker-my-jobs' } },
  { label: 'Việc đã hoàn thành', value: profile.value?.completedCount ?? '—', hint: 'Xem lại các việc đã làm', to: { name: 'worker-my-jobs', query: { status: 'Completed' } } },
  {
    label: 'Điểm đánh giá',
    value: profile.value?.reviewCount ? `${profile.value.avgRating.toFixed(1)} ★` : '—',
    hint: profile.value?.reviewCount ? `Từ ${profile.value.reviewCount} đánh giá` : 'Chưa có đánh giá',
    to: { name: 'worker-reviews' },
  },
])
</script>

<template>
  <h1 class="text-h5 mb-5">Xin chào, {{ auth.user?.fullName }}</h1>
  <v-alert v-if="info" :type="info.type" variant="tonal" :title="info.title" class="mb-5">
    {{ info.text }}
    <div class="mt-3">
      <v-btn :to="{ name: 'worker-work-profile' }" color="primary" variant="flat" size="small">Xem hồ sơ nhân viên</v-btn>
    </div>
  </v-alert>

  <template v-if="canSeeJobs">
    <div class="tiles mb-8">
      <v-card v-for="t in tiles" :key="t.label" :to="t.to" class="pa-4" data-testid="tile">
        <div class="text-body-2 text-medium-emphasis">{{ t.label }}</div>
        <div class="text-h5 my-1" :class="{ 'text-primary': t.highlight }">{{ t.value }}</div>
        <div class="text-caption text-medium-emphasis">{{ t.hint }}</div>
      </v-card>
    </div>

    <div class="d-flex align-center mb-3">
      <h2 class="text-h6">Lịch làm sắp tới</h2>
      <v-spacer />
      <v-btn v-if="shown.length" variant="text" color="primary" size="small" append-icon="mdi-arrow-right" :to="{ name: 'worker-my-jobs' }">
        Xem tất cả
      </v-btn>
    </div>
    <v-progress-linear v-if="loading" indeterminate color="primary" />
    <v-alert v-else-if="error" type="error" variant="tonal">Không tải được lịch làm. Vui lòng tải lại trang.</v-alert>
    <v-card v-else-if="!shown.length" class="text-center pa-10">
      <v-icon icon="mdi-calendar-check-outline" size="40" color="primary" />
      <p class="mt-3 mb-0">Bạn chưa có việc nào sắp làm.</p>
      <v-btn v-if="approval === 'Approved'" class="mt-4" color="primary" variant="tonal" :to="{ name: 'worker-jobs' }">Xem việc mới</v-btn>
    </v-card>
    <div v-else class="d-flex flex-column ga-4">
      <BookingCard v-for="j in shown" :key="j.id" :booking="j" viewer="Worker" />
    </div>
  </template>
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
