<script setup>
import { computed, defineAsyncComponent, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import BookingHistory from '../../components/common/BookingHistory.vue'
import InfoRow from '../../components/common/InfoRow.vue'
import { useNotifyStore } from '../../stores/notify'
import { completeJob, getMyJob, markJobPaid, releaseJob, startJob } from '../../services/workerJobApi'
import { getErrorCode, getErrorMessage } from '../../utils/apiError'
import { directionsUrl, toPoint } from '../../utils/geo'
import { pageTitle } from '../../utils/brand'
import {
  PAYMENT_METHODS, PAYMENT_STATUS, formatDateTime, formatMoney, formatSchedule, formatTime,
  jobStatus, quantityUnitText,
} from '../../utils/labels'

// Chi tiet viec da nhan (WK-05, D45): lien he khach, bat dau -> hoan thanh -> da thu tien.
// Cac nut chi hien theo co canStart/canComplete/canMarkPaid do server tinh.
const MapBox = defineAsyncComponent(() => import('../../components/map/MapBox.vue'))
const route = useRoute()
const notify = useNotifyStore()

const job = ref(null)
const loading = ref(true)
const notFound = ref(false)
const error = ref('')

async function load() {
  loading.value = true
  error.value = ''
  notFound.value = false
  try {
    job.value = await getMyJob(route.params.id)
    document.title = pageTitle(`Việc ${job.value.bookingCode}`)
  } catch (e) {
    job.value = null
    if (getErrorCode(e) === 'NOT_FOUND') notFound.value = true
    else error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}
watch(() => route.params.id, (id) => { if (id) load() }, { immediate: true })

const CANCELLED_BY_FOR_WORKER = { Customer: 'khách', Worker: 'bạn', Admin: 'quản trị viên', System: 'hệ thống' }
const status = computed(() => jobStatus(job.value?.status))
const isCash = computed(() => job.value?.paymentMethod === 'Cash')
const place = computed(() => toPoint(job.value?.latitude, job.value?.longitude))
// Da nhan nhung chua toi gio bat dau -> hien gio duoc bat dau
const waitingToStart = computed(() => job.value?.status === 'Confirmed' && !job.value.canStart)

// ----- Thao tac (co hop thoai xac nhan) -----
const ACTIONS = {
  start: {
    title: 'Bắt đầu làm việc?', text: 'Xác nhận bạn đã tới nơi và bắt đầu làm.', button: 'Bắt đầu', color: 'primary',
    call: startJob, done: 'Đã bắt đầu. Chúc bạn làm việc thuận lợi!',
  },
  complete: {
    title: 'Hoàn thành việc?', text: 'Xác nhận bạn đã làm xong. Sau bước này không quay lại được.', button: 'Hoàn thành', color: 'success',
    call: completeJob, done: 'Đã hoàn thành việc.',
  },
  paid: {
    title: 'Đã thu tiền?', text: '', button: 'Đã thu tiền', color: 'success',
    call: markJobPaid, done: 'Đã ghi nhận thu tiền.',
  },
}
const pending = ref(null) // khoa cua ACTIONS dang mo hop thoai
const acting = ref(false)
const actionError = ref('')
const action = computed(() => (pending.value ? ACTIONS[pending.value] : null))
const paidText = computed(() => job.value
  ? `Xác nhận đã nhận đủ ${formatMoney(job.value.totalPrice)} (${PAYMENT_METHODS[job.value.paymentMethod].toLowerCase()}).`
  : '')

function open(kind) {
  pending.value = kind
  actionError.value = ''
}

async function run() {
  acting.value = true
  actionError.value = ''
  try {
    job.value = await action.value.call(job.value.id)
    notify.success(action.value.done)
    pending.value = null
  } catch (e) {
    actionError.value = getErrorMessage(e)
    // Don vua doi (khach huy...) -> tai lai de thay trang thai moi
    if (e?.response?.status === 409) getMyJob(job.value.id).then((j) => { job.value = j }).catch(() => {})
  } finally {
    acting.value = false
  }
}

const dialogOpen = computed({
  get: () => !!pending.value,
  set: (v) => { if (!v && !acting.value) pending.value = null },
})

// ----- Bo nhan (WK-06, D46): con >= 4h truoc gio hen; xong thi viec quay ve hang cho -----
const router = useRouter()
const releaseOpen = ref(false)
const releaseReason = ref('')
const releasing = ref(false)
const releaseError = ref('')

function openRelease() {
  releaseReason.value = ''
  releaseError.value = ''
  releaseOpen.value = true
}

async function doRelease() {
  releasing.value = true
  releaseError.value = ''
  try {
    await releaseJob(job.value.id, releaseReason.value)
    notify.success(`Đã bỏ nhận việc ${job.value.bookingCode}. Việc đã quay lại danh sách việc mới.`)
    releaseOpen.value = false
    router.push({ name: 'worker-my-jobs' })
  } catch (e) {
    releaseError.value = getErrorMessage(e)
    if (e?.response?.status === 409) getMyJob(job.value.id).then((j) => { job.value = j }).catch(() => {})
  } finally {
    releasing.value = false
  }
}
</script>

<template>
  <v-btn variant="text" prepend-icon="mdi-arrow-left" class="mb-2 px-0" :to="{ name: 'worker-my-jobs' }">Việc của tôi</v-btn>

  <v-progress-linear v-if="loading && !job" indeterminate color="primary" />

  <v-sheet v-else-if="notFound" class="text-center py-12" color="grey-lighten-4" rounded>
    <v-icon icon="mdi-file-search-outline" size="48" color="grey" />
    <p class="mt-3 mb-4">Không tìm thấy việc này.</p>
    <v-btn color="primary" variant="tonal" :to="{ name: 'worker-my-jobs' }">Về danh sách việc</v-btn>
  </v-sheet>

  <v-alert v-else-if="error" type="error" variant="tonal">
    {{ error }}
    <template #append><v-btn variant="text" @click="load">Thử lại</v-btn></template>
  </v-alert>

  <template v-else-if="job">
    <div class="d-flex align-center flex-wrap ga-2 mb-5">
      <div>
        <div class="d-flex align-center flex-wrap ga-3">
          <h1 class="text-h5">Việc {{ job.bookingCode }}</h1>
          <v-chip :color="status.color" :prepend-icon="status.icon" variant="tonal" size="small">{{ status.text }}</v-chip>
        </div>
        <p class="text-body-2 text-medium-emphasis mb-0 mt-1">{{ job.serviceName }} · {{ formatMoney(job.totalPrice) }}</p>
      </div>
      <v-spacer />
      <v-btn variant="text" prepend-icon="mdi-refresh" :loading="loading" @click="load">Tải lại</v-btn>
    </div>

    <!-- Buoc tiep theo -->
    <v-card v-if="job.canStart || job.canComplete || job.canMarkPaid || waitingToStart" class="next mb-5" color="primary-soft" data-testid="next-step">
      <template v-if="waitingToStart">
        <div class="next-text"><v-icon icon="mdi-clock-outline" color="primary" />
          <span>Bạn bấm "Bắt đầu" được từ <strong>{{ formatDateTime(job.startAvailableAt) }}</strong> (30 phút trước giờ hẹn).</span>
        </div>
        <v-btn color="primary" variant="flat" disabled>Bắt đầu</v-btn>
      </template>
      <template v-else-if="job.canStart">
        <div class="next-text"><v-icon icon="mdi-play-circle-outline" color="primary" />
          <span>Đã tới giờ làm. Bấm "Bắt đầu" khi bạn tới nơi.</span>
        </div>
        <v-btn color="primary" variant="flat" prepend-icon="mdi-play" @click="open('start')">Bắt đầu</v-btn>
      </template>
      <template v-else-if="job.canComplete">
        <div class="next-text"><v-icon icon="mdi-progress-clock" color="info" />
          <span>Đang làm. Làm xong thì bấm "Hoàn thành".</span>
        </div>
        <v-btn color="success" variant="flat" prepend-icon="mdi-check" @click="open('complete')">Hoàn thành</v-btn>
      </template>
      <template v-else-if="job.canMarkPaid">
        <div class="next-text"><v-icon icon="mdi-cash-check" color="success" />
          <span>Đã hoàn thành. Thu {{ formatMoney(job.totalPrice) }} rồi bấm "Đã thu tiền".</span>
        </div>
        <v-btn color="success" variant="flat" prepend-icon="mdi-cash-check" @click="open('paid')">Đã thu tiền</v-btn>
      </template>
    </v-card>

    <v-alert v-if="job.status === 'Cancelled'" type="error" variant="tonal" class="mb-4">
      Đơn đã bị huỷ bởi {{ CANCELLED_BY_FOR_WORKER[job.cancelledBy] ?? '—' }}.
      Bạn không cần tới làm nữa.
      <div v-if="job.cancelReason" class="mt-1">Lý do: {{ job.cancelReason }}</div>
    </v-alert>
    <v-alert v-else-if="job.status === 'Completed' && job.paymentStatus === 'Paid'" type="success" variant="tonal" class="mb-4">
      Đã hoàn thành. {{ isCash ? 'Đã thu tiền' : 'HomeClean đã nhận tiền' }} lúc {{ formatDateTime(job.paidAt) }}.
    </v-alert>
    <v-alert v-else-if="job.status === 'Completed' && !isCash" type="info" variant="tonal" class="mb-4">
      Khách chuyển khoản cho HomeClean. Khi quản trị viên xác nhận đã nhận tiền, {{ formatMoney(job.totalPrice - job.commissionAmount) }} được cộng vào ví của bạn.
    </v-alert>

    <!-- May tinh: 2 cot. Dien thoai: khach + cong viec -> thanh toan -> bo nhan, danh gia, lich su -->
    <div class="detail">
      <div class="area-info">
        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Khách hàng</v-card-title>
          <v-divider />
          <v-card-text v-if="job.contactPhone" class="pt-2">
            <InfoRow icon="mdi-account-outline" label="Tên khách">{{ job.contactName }}</InfoRow>
            <InfoRow icon="mdi-map-marker-outline" label="Địa chỉ">{{ job.addressDetail }}, {{ job.districtName }}</InfoRow>
            <v-btn :href="`tel:${job.contactPhone}`" prepend-icon="mdi-phone" variant="tonal" color="primary" block class="mt-2">
              {{ job.contactPhone }}
            </v-btn>
            <template v-if="place">
              <MapBox :pin="place" :height="220" label="Bản đồ nhà khách" class="mt-4" />
              <v-btn :href="directionsUrl(place)" target="_blank" rel="noopener" prepend-icon="mdi-directions" variant="tonal" block class="mt-2">
                Chỉ đường (Google Maps)
              </v-btn>
            </template>
          </v-card-text>
          <v-card-text v-else class="text-medium-emphasis">Thông tin liên hệ đã ẩn vì đơn không còn hiệu lực.</v-card-text>
        </v-card>

        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Công việc</v-card-title>
          <v-divider />
          <v-card-text class="py-2">
            <InfoRow icon="mdi-broom" label="Dịch vụ">{{ job.serviceName }}</InfoRow>
            <InfoRow icon="mdi-calendar-clock" label="Thời gian">{{ formatSchedule(job.scheduledStart, job.scheduledEnd) }}</InfoRow>
            <InfoRow icon="mdi-counter" label="Số lượng">{{ quantityUnitText(job.pricingType, job.quantity) }}</InfoRow>
            <InfoRow v-if="job.note" icon="mdi-note-text-outline" label="Khách ghi chú">{{ job.note }}</InfoRow>
            <InfoRow v-if="job.acceptedAt" icon="mdi-hand-back-right-outline" label="Bạn nhận lúc">{{ formatDateTime(job.acceptedAt) }}</InfoRow>
            <InfoRow v-if="job.completedAt" icon="mdi-check-circle-outline" label="Hoàn thành lúc">{{ formatDateTime(job.completedAt) }}</InfoRow>
          </v-card-text>
        </v-card>
      </div>

      <div class="area-side">
        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Thanh toán</v-card-title>
          <v-divider />
          <v-card-text>
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Đơn giá</span><span>{{ formatMoney(job.unitPrice) }}</span>
            </div>
            <div class="d-flex justify-space-between align-center mb-3">
              <span class="font-weight-bold">{{ isCash ? 'Cần thu' : 'Khách trả' }}</span>
              <span class="text-h6 text-primary font-weight-bold">{{ formatMoney(job.totalPrice) }}</span>
            </div>
            <template v-if="job.commissionAmount && job.status !== 'Cancelled'">
              <div class="d-flex justify-space-between mb-1">
                <span class="text-medium-emphasis">Hoa hồng HomeClean</span><span>-{{ formatMoney(job.commissionAmount) }}</span>
              </div>
              <div class="d-flex justify-space-between mb-3">
                <span class="text-medium-emphasis">Bạn thực nhận</span><strong>{{ formatMoney(job.totalPrice - job.commissionAmount) }}</strong>
              </div>
            </template>
            <div class="d-flex justify-space-between mb-1">
              <span class="text-medium-emphasis">Cách trả</span><span>{{ PAYMENT_METHODS[job.paymentMethod] }}</span>
            </div>
            <div class="d-flex justify-space-between">
              <span class="text-medium-emphasis">Tình trạng</span><span>{{ PAYMENT_STATUS[job.paymentStatus] }}</span>
            </div>
          </v-card-text>
        </v-card>
      </div>

      <div class="area-more">
        <v-card v-if="job.review">
          <v-card-title class="text-subtitle-1 font-weight-bold">Khách đánh giá</v-card-title>
          <v-divider />
          <v-card-text>
            <v-rating :model-value="job.review.rating" readonly density="compact" color="amber" size="small" />
            <div v-if="job.review.comment" class="mt-1" style="white-space: pre-line">{{ job.review.comment }}</div>
            <div class="text-caption text-medium-emphasis mt-1">{{ formatDateTime(job.review.createdAt) }}</div>
          </v-card-text>
        </v-card>
        <!-- Bo nhan: chi viec da nhan, chua bat dau -->
        <v-card v-if="job.status === 'Confirmed'">
          <v-card-text class="d-flex align-center flex-wrap ga-3">
            <template v-if="job.canRelease">
              <span class="text-body-2">
                Không thể đi làm? Bạn bỏ nhận được trước <strong>{{ formatDateTime(job.releaseDeadline) }}</strong>
                (4 giờ trước giờ hẹn). Việc sẽ quay lại cho nhân viên khác nhận.
              </span>
              <v-spacer />
              <v-btn color="error" variant="tonal" prepend-icon="mdi-hand-back-left-off-outline" @click="openRelease">
                Bỏ nhận
              </v-btn>
            </template>
            <span v-else class="text-body-2 text-medium-emphasis">
              Đã quá hạn bỏ nhận (4 giờ trước giờ hẹn). Nếu không thể tới làm, hãy liên hệ quản trị viên.
            </span>
          </v-card-text>
        </v-card>

        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Lịch sử trạng thái</v-card-title>
          <v-divider />
          <v-card-text>
            <BookingHistory :history="job.history" viewer="Worker" :status-text="jobStatus" />
          </v-card-text>
        </v-card>
      </div>
    </div>

    <v-dialog v-model="dialogOpen" max-width="440" :persistent="acting">
      <v-card v-if="action">
        <v-card-title class="text-wrap">{{ action.title }}</v-card-title>
        <v-card-text>
          <v-alert v-if="actionError" type="error" variant="tonal" density="compact" class="mb-3">{{ actionError }}</v-alert>
          {{ pending === 'paid' ? paidText : action.text }}
          <div v-if="pending === 'complete' && isCash" class="mt-2">
            Ví của bạn bị trừ {{ formatMoney(job.commissionAmount) }} tiền hoa hồng.
          </div>
          <div v-if="pending === 'start'" class="text-caption text-medium-emphasis mt-2">
            Giờ hẹn: {{ formatTime(job.scheduledStart) }} – {{ formatTime(job.scheduledEnd) }}
          </div>
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" :disabled="acting" @click="pending = null">Đóng</v-btn>
          <v-btn :color="action.color" variant="flat" :loading="acting" @click="run">{{ action.button }}</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <v-dialog v-model="releaseOpen" max-width="460" :persistent="releasing">
      <v-card>
        <v-card-title class="text-wrap">Bỏ nhận việc {{ job.bookingCode }}?</v-card-title>
        <v-card-text>
          <v-alert v-if="releaseError" type="error" variant="tonal" density="compact" class="mb-3">{{ releaseError }}</v-alert>
          <p class="mb-3">
            Việc sẽ quay lại danh sách việc mới và bạn không còn xem được thông tin khách.
            Số lần bỏ nhận được ghi vào hồ sơ của bạn.
          </p>
          <v-textarea
            v-model="releaseReason" label="Lý do (không bắt buộc)" rows="2" auto-grow
            counter="500" maxlength="500" :disabled="releasing"
          />
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" :disabled="releasing" @click="releaseOpen = false">Đóng</v-btn>
          <v-btn color="error" variant="flat" :loading="releasing" @click="doRelease">Bỏ nhận</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </template>
</template>

<style scoped>
.next {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 16px;
}
.next-text {
  display: flex;
  gap: 12px;
  flex: 1 1 260px;
}
.detail,
.detail > div {
  display: grid;
  gap: 16px;
  align-content: start;
  min-width: 0;
}
@media (max-width: 599px) {
  .next > .v-btn {
    width: 100%;
  }
}
@media (min-width: 960px) {
  .detail {
    grid-template-columns: 7fr 5fr;
    grid-template-areas: 'info side' 'more side';
    grid-template-rows: auto 1fr;
    gap: 20px;
  }
  .area-info { grid-area: info; }
  .area-side { grid-area: side; }
  .area-more { grid-area: more; }
}
</style>
