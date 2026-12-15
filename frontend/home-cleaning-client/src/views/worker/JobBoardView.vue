<script setup>
import { computed, defineAsyncComponent, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useNotifyStore } from '../../stores/notify'
import { getMyWorkerProfile } from '../../services/workerApi'
import { getMyWallet } from '../../services/walletApi'
import { acceptJob, listJobs } from '../../services/workerJobApi'
import { getErrorCode, getErrorMessage } from '../../utils/apiError'
import { formatKm, toPoint } from '../../utils/geo'
import {
  PAYMENT_METHODS, formatDateTime, formatMoney, formatSchedule, quantityUnitText,
} from '../../utils/labels'

// Viec moi trong khu vuc cua minh (WK-03, D43). Khong realtime: tu tai lai moi 20 giay (D34).
// Chua nhan thi KHONG thay dia chi / SDT khach (D14).
const MapBox = defineAsyncComponent(() => import('../../components/map/MapBox.vue'))
const REFRESH_SECONDS = 20
const router = useRouter()
const notify = useNotifyStore()

const areas = ref([])
const districtId = ref(null)
const sort = ref('Distance') // D57: gan truoc
const view = ref('list') // list | map
const home = ref(null) // noi xuat phat da ghim trong ho so
const profileLoaded = ref(false)
const wallet = ref(null)
const page = ref(1)
const pageSize = 12
const items = ref([])
const total = ref(0)
const loading = ref(false)
const error = ref('')
const notApproved = ref('')
const lastLoaded = ref(null)

const pageCount = computed(() => Math.max(1, Math.ceil(total.value / pageSize)))

// Dang bi chan vi no thi hoi lai moi lan tai, de mo khoa ngay khi Admin duyet nap tien. Loi: server van chan luc nhan viec.
async function loadWallet() {
  if (wallet.value && !wallet.value.reachedDebtLimit) return
  wallet.value = await getMyWallet().catch(() => wallet.value)
}

async function load({ silent = false } = {}) {
  if (!silent) loading.value = true
  loadWallet()
  error.value = ''
  try {
    const result = await listJobs({ page: page.value, pageSize, districtId: districtId.value, sort: sort.value })
    items.value = result.items
    total.value = result.total
    lastLoaded.value = new Date()
    notApproved.value = ''
    // Trang hien tai trong rong (viec vua bi nguoi khac nhan) -> lui ve trang truoc
    if (!result.items.length && page.value > 1) page.value -= 1
  } catch (e) {
    if (getErrorCode(e) === 'WORKER_NOT_APPROVED') {
      notApproved.value = getErrorMessage(e)
      stopTimer()
    } else if (!silent) error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

watch([districtId, sort], () => {
  if (page.value !== 1) page.value = 1
  else load()
})
watch(page, () => load())

// Ban do: vi tri da lam mo ve luoi nen nhieu viec co the cung mot diem -> gom thanh mot vong tron
const spotOf = (j) => (j.approxLatitude == null ? null : `${j.approxLatitude.toFixed(4)},${j.approxLongitude.toFixed(4)}`)
const spot = ref(null) // vong tron dang chon
const mapMarkers = computed(() => {
  const groups = Map.groupBy(items.value.filter(spotOf), spotOf)
  return [...groups].map(([id, jobs]) => ({
    id, lat: jobs[0].approxLatitude, lng: jobs[0].approxLongitude, approx: true,
    title: jobs.length > 1 ? `${jobs.length} việc` : `${jobs[0].serviceName} · ${formatMoney(jobs[0].totalPrice)}`,
  }))
})
const withoutPlace = computed(() => items.value.filter((j) => !spotOf(j)).length)
const shownJobs = computed(() => (view.value === 'map' ? items.value.filter((j) => spot.value && spotOf(j) === spot.value) : items.value))

// ----- Tu tai lai: dung khi tab bi an, tai ngay khi quay lai -----
let timer = null
function startTimer() {
  stopTimer()
  timer = setInterval(() => { if (!document.hidden && !accepting.value) load({ silent: true }) }, REFRESH_SECONDS * 1000)
}
function stopTimer() {
  clearInterval(timer)
  timer = null
}
function onVisible() {
  if (!document.hidden && !notApproved.value) load({ silent: true })
}

onMounted(async () => {
  getMyWorkerProfile().then((p) => {
    areas.value = p.districts
    home.value = toPoint(p.baseLatitude, p.baseLongitude)
    profileLoaded.value = true
  }).catch(() => {})
  await load()
  if (!notApproved.value) startTimer()
  document.addEventListener('visibilitychange', onVisible)
})
onBeforeUnmount(() => {
  stopTimer()
  document.removeEventListener('visibilitychange', onVisible)
})

// ----- Nhan viec -----
const confirmJob = ref(null)
const accepting = ref(false)
const acceptError = ref('')

function openAccept(job) {
  confirmJob.value = job
  acceptError.value = ''
}

async function accept() {
  accepting.value = true
  acceptError.value = ''
  try {
    const job = await acceptJob(confirmJob.value.id)
    notify.success(`Đã nhận việc ${job.bookingCode}. Hãy liên hệ khách trước giờ hẹn.`)
    confirmJob.value = null
    router.push({ name: 'worker-my-job-detail', params: { id: job.id } })
  } catch (e) {
    acceptError.value = getErrorMessage(e)
    // Viec da bi nguoi khac nhan / het han / trung lich -> danh sach da cu, tai lai
    if (e?.response?.status === 409 || e?.response?.status === 404) load({ silent: true })
  } finally {
    accepting.value = false
  }
}

const dialogOpen = computed({
  get: () => !!confirmJob.value,
  set: (v) => { if (!v && !accepting.value) confirmJob.value = null },
})
</script>

<template>
  <div class="d-flex align-end flex-wrap ga-3 mb-5">
    <div class="intro">
      <h1 class="text-h5">Việc mới</h1>
      <p class="text-body-2 text-medium-emphasis mt-1 mb-0">
        Đơn đang chờ trong khu vực của bạn, không trùng giờ với việc đã nhận. Ai nhận trước thì được việc.
      </p>
    </div>
    <v-spacer />
    <div class="d-flex align-center flex-wrap ga-2">
      <span v-if="lastLoaded && !notApproved" class="text-caption text-medium-emphasis">
        Cập nhật {{ lastLoaded.toLocaleTimeString('vi-VN') }} · tự tải mỗi {{ REFRESH_SECONDS }} giây
      </span>
      <v-btn variant="text" size="small" prepend-icon="mdi-refresh" :loading="loading" :disabled="!!notApproved" @click="load()">Tải lại</v-btn>
    </div>
  </div>

  <v-alert v-if="notApproved" type="warning" variant="tonal" class="mb-4">
    {{ notApproved }}
    <template #append>
      <v-btn variant="tonal" :to="{ name: 'worker-work-profile' }">Xem hồ sơ nhân viên</v-btn>
    </template>
  </v-alert>

  <template v-else>
    <v-chip-group v-if="areas.length > 1" v-model="districtId" color="primary" class="mb-2">
      <v-chip :value="null" filter variant="outlined">Tất cả khu vực</v-chip>
      <v-chip v-for="d in areas" :key="d.id" :value="d.id" filter variant="outlined">{{ d.name }}</v-chip>
    </v-chip-group>

    <v-alert v-if="wallet?.reachedDebtLimit" type="warning" variant="tonal" class="mb-4" data-testid="debt-limit">
      Ví của bạn đang nợ {{ formatMoney(-wallet.balance) }}. Nợ từ {{ formatMoney(wallet.maxDebt) }} trở lên thì chưa nhận được việc mới. Việc đã nhận vẫn làm bình thường.
      <div class="mt-3"><v-btn color="primary" variant="flat" size="small" :to="{ name: 'worker-wallet' }">Nạp tiền vào ví</v-btn></div>
    </v-alert>

    <div class="d-flex flex-wrap align-center ga-3 mb-4">
      <v-btn-toggle v-model="view" mandatory density="comfortable" variant="outlined" color="primary" aria-label="Cách xem">
        <v-btn value="list" prepend-icon="mdi-view-list-outline">Danh sách</v-btn>
        <v-btn value="map" prepend-icon="mdi-map-outline">Bản đồ</v-btn>
      </v-btn-toggle>
      <v-btn-toggle v-if="home" v-model="sort" mandatory density="comfortable" variant="outlined" color="primary" aria-label="Sắp xếp">
        <v-btn value="Distance">Gần nhất</v-btn>
        <v-btn value="Time">Sớm nhất</v-btn>
      </v-btn-toggle>
      <span v-else-if="profileLoaded" class="text-body-2">
        <router-link :to="{ name: 'worker-work-profile' }">Ghim nơi xuất phát trong hồ sơ</router-link> để việc gần bạn hiện trước.
      </span>
    </div>

    <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">{{ error }}</v-alert>
    <v-progress-linear v-if="loading && !items.length" indeterminate color="primary" />

    <v-card v-else-if="!items.length" class="text-center pa-10">
      <v-icon icon="mdi-briefcase-search-outline" size="40" color="primary" />
      <p class="font-weight-bold mt-3 mb-1">Hiện chưa có việc mới phù hợp</p>
      <p class="text-body-2 text-medium-emphasis mb-0">Trang tự kiểm tra lại mỗi {{ REFRESH_SECONDS }} giây.</p>
    </v-card>

    <template v-else>
      <div v-if="view === 'map'" class="mb-4">
        <MapBox :pin="home" :markers="mapMarkers" :height="460" label="Bản đồ việc mới" @select="spot = $event" />
        <p class="text-body-2 text-medium-emphasis mt-2 mb-0">
          Vòng tròn là khu vực gần đúng, địa chỉ cụ thể hiện sau khi bạn nhận việc. Bấm vào vòng tròn để xem việc.
          <template v-if="withoutPlace">{{ withoutPlace }} việc chưa có vị trí, xem ở "Danh sách".</template>
        </p>
      </div>

      <div class="jobs">
        <v-card v-for="job in shownJobs" :key="job.id" class="job" data-testid="job-card">
          <div class="d-flex justify-space-between align-center ga-2 text-caption text-medium-emphasis mb-1">
            <span>{{ job.bookingCode }}</span>
            <span>{{ PAYMENT_METHODS[job.paymentMethod] }}</span>
          </div>
          <h2 class="text-subtitle-1 font-weight-bold">{{ job.serviceName }}</h2>
          <div class="d-flex align-baseline ga-2">
            <span class="text-h6 text-primary text-no-wrap">{{ formatMoney(job.totalPrice) }}</span>
            <span class="text-body-2 text-medium-emphasis">{{ quantityUnitText(job.pricingType, job.quantity) }}</span>
          </div>
          <v-divider class="my-3" />
          <div class="line"><v-icon icon="mdi-calendar-clock" size="18" />{{ formatSchedule(job.scheduledStart, job.scheduledEnd) }}</div>
          <div class="line"><v-icon icon="mdi-map-marker-outline" size="18" /><span>Khu vực {{ job.districtName }}<template v-if="job.distanceKm != null"> · <strong>cách bạn khoảng {{ formatKm(job.distanceKm) }}</strong></template></span></div>
          <div v-if="job.note" class="line"><v-icon icon="mdi-note-text-outline" size="18" /><span class="note">{{ job.note }}</span></div>
          <div class="foot">
            <div class="text-caption text-medium-emphasis mb-2">Hạn nhận: {{ formatDateTime(job.expiresAt) }}</div>
            <v-btn color="primary" variant="flat" block prepend-icon="mdi-hand-back-right-outline" :disabled="wallet?.reachedDebtLimit" @click="openAccept(job)">Nhận việc</v-btn>
          </div>
        </v-card>
      </div>
    </template>

    <v-pagination v-if="pageCount > 1" v-model="page" :length="pageCount" density="comfortable" active-color="primary" class="mt-6" />
  </template>

  <!-- Xac nhan nhan viec -->
  <v-dialog v-model="dialogOpen" max-width="480" :persistent="accepting">
    <v-card v-if="confirmJob">
      <v-card-title class="text-wrap">Nhận việc {{ confirmJob.bookingCode }}?</v-card-title>
      <v-card-text>
        <v-alert v-if="acceptError" type="error" variant="tonal" density="compact" class="mb-3">{{ acceptError }}</v-alert>
        <div class="mb-1"><strong>{{ confirmJob.serviceName }}</strong> · {{ quantityUnitText(confirmJob.pricingType, confirmJob.quantity) }}</div>
        <div class="mb-1">{{ formatSchedule(confirmJob.scheduledStart, confirmJob.scheduledEnd) }}</div>
        <div class="mb-3">Khu vực {{ confirmJob.districtName }}<template v-if="confirmJob.distanceKm != null"> (cách bạn khoảng {{ formatKm(confirmJob.distanceKm) }})</template> · {{ formatMoney(confirmJob.totalPrice) }}</div>
        <p class="text-body-2 text-medium-emphasis mb-0">
          Sau khi nhận, bạn sẽ thấy địa chỉ và số điện thoại của khách. Hãy chắc chắn bạn sắp xếp được thời gian trước khi nhận.
        </p>
      </v-card-text>
      <v-card-actions>
        <v-spacer />
        <v-btn variant="text" :disabled="accepting" @click="confirmJob = null">Đóng</v-btn>
        <v-btn color="primary" variant="flat" :loading="accepting" :disabled="wallet?.reachedDebtLimit" @click="accept">Nhận việc</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.intro {
  max-width: 560px;
}
.jobs {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(100%, 320px), 1fr));
  gap: 16px;
}
.job {
  display: flex;
  flex-direction: column;
  padding: 16px;
  font-variant-numeric: tabular-nums;
}
.line {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  margin-bottom: 6px;
  font-size: 0.875rem;
  color: rgb(var(--v-theme-secondary));
}
.line .v-icon {
  margin-top: 1px;
  opacity: 0.7;
}
.note {
  white-space: pre-line;
  overflow-wrap: anywhere;
}
.foot {
  margin-top: auto;
  padding-top: 10px;
}
</style>
