<script setup>
import { computed, defineAsyncComponent, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import BookingHistory from '../../components/common/BookingHistory.vue'
import FormDialog from '../../components/common/FormDialog.vue'
import InfoRow from '../../components/common/InfoRow.vue'
import { useNotifyStore } from '../../stores/notify'
import { cancelAdminBooking, confirmTransfer, getAdminBooking, getNearestWorkers } from '../../services/adminBookingApi'
import { getErrorCode, getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { formatKm, toPoint } from '../../utils/geo'
import { pageTitle } from '../../utils/brand'
import { rules } from '../../utils/validators'
import {
  PAYMENT_METHODS, PAYMENT_STATUS, bookingStatus, formatDateTime, formatMoney, formatSchedule, quantityUnitText,
} from '../../utils/labels'

// Admin xem chi tiet don va huy (BK-09, D51): chi Pending/Confirmed, ly do bat buoc, khong bi gioi han 4 gio.
const MapBox = defineAsyncComponent(() => import('../../components/map/MapBox.vue'))
const route = useRoute()
const notify = useNotifyStore()

// Nhin tu phia Admin: ghi ro ai huy
const CANCELLED_BY_ADMIN_VIEW = { Customer: 'Khách', Worker: 'Nhân viên', Admin: 'Quản trị viên', System: 'Hệ thống' }

const booking = ref(null)
const loading = ref(true)
const notFound = ref(false)
const error = ref('')

async function load() {
  loading.value = true
  error.value = ''
  notFound.value = false
  try {
    booking.value = await getAdminBooking(route.params.id)
    document.title = pageTitle(`Đơn ${booking.value.bookingCode}`)
  } catch (e) {
    booking.value = null
    if (getErrorCode(e) === 'NOT_FOUND') notFound.value = true
    else error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}
watch(() => route.params.id, (id) => { if (id) load() }, { immediate: true })

const status = computed(() => bookingStatus(booking.value?.status))

// ----- Nhan vien gan nhat cho don chua ai nhan (D57): de goi dien nhac, khong phan cong -----
const place = computed(() => toPoint(booking.value?.latitude, booking.value?.longitude))
const nearest = ref(null)
const nearestError = ref('')

watch(booking, async (b) => {
  nearest.value = null
  nearestError.value = ''
  if (b?.status !== 'Pending') return
  try {
    const list = await getNearestWorkers(b.id)
    if (booking.value?.id === b.id) nearest.value = list
  } catch (e) {
    nearestError.value = getErrorMessage(e)
  }
})
const workerMarkers = computed(() => (nearest.value ?? [])
  .map((w, i) => ({ id: w.userId, lat: w.latitude, lng: w.longitude, title: w.fullName, text: i + 1 }))
  .filter((m) => m.lat != null))

// ----- Xac nhan da nhan chuyen khoan (D56) -----
const transferOpen = ref(false)
const confirming = ref(false)
const transferError = ref('')

async function submitTransfer() {
  confirming.value = true
  transferError.value = ''
  try {
    booking.value = await confirmTransfer(booking.value.id)
    transferOpen.value = false
    notify.success('Đã xác nhận. Ví của nhân viên đã được cộng tiền.')
  } catch (e) {
    transferError.value = getErrorMessage(e)
    if (e?.response?.status === 409) getAdminBooking(booking.value.id).then((b) => { booking.value = b }).catch(() => {})
  } finally {
    confirming.value = false
  }
}

// ----- Huy don -----
const cancelOpen = ref(false)
const cancelReason = ref('')
const cancelling = ref(false)
const cancelError = ref('')
const cancelFieldErrors = ref({})

function openCancel() {
  cancelReason.value = ''
  cancelError.value = ''
  cancelFieldErrors.value = {}
  cancelOpen.value = true
}

async function submitCancel() {
  cancelling.value = true
  cancelError.value = ''
  cancelFieldErrors.value = {}
  try {
    booking.value = await cancelAdminBooking(booking.value.id, cancelReason.value.trim())
    cancelOpen.value = false
    notify.success('Đã huỷ đơn.')
  } catch (e) {
    cancelError.value = getErrorMessage(e)
    cancelFieldErrors.value = getFieldErrors(e)
    // Don vua doi trang thai (nhan vien vua bat dau lam...) -> tai lai de thay trang thai moi
    if (e?.response?.status === 409) {
      getAdminBooking(booking.value.id).then((b) => { booking.value = b }).catch(() => {})
    }
  } finally {
    cancelling.value = false
  }
}
</script>

<template>
  <v-btn variant="text" prepend-icon="mdi-arrow-left" class="mb-2 px-0" :to="{ name: 'admin-bookings' }">
    Đơn đặt lịch
  </v-btn>

  <v-progress-linear v-if="loading && !booking" indeterminate color="primary" />

  <v-sheet v-else-if="notFound" class="text-center py-12" color="grey-lighten-4" rounded>
    <v-icon icon="mdi-file-search-outline" size="48" color="grey" />
    <p class="mt-3 mb-4">Không tìm thấy đơn này.</p>
    <v-btn color="primary" variant="tonal" :to="{ name: 'admin-bookings' }">Về danh sách đơn</v-btn>
  </v-sheet>

  <v-alert v-else-if="error" type="error" variant="tonal">
    {{ error }}
    <template #append><v-btn variant="text" @click="load">Thử lại</v-btn></template>
  </v-alert>

  <template v-else-if="booking">
    <div class="d-flex align-center flex-wrap ga-2 mb-5">
      <div>
        <div class="d-flex align-center flex-wrap ga-3">
          <h1 class="text-h5">Đơn {{ booking.bookingCode }}</h1>
          <v-chip :color="status.color" :prepend-icon="status.icon" variant="tonal" size="small">{{ status.text }}</v-chip>
        </div>
        <p class="text-body-2 text-medium-emphasis mb-0 mt-1">{{ booking.serviceName }} · {{ formatMoney(booking.totalPrice) }}</p>
      </div>
      <v-spacer />
      <v-btn variant="text" prepend-icon="mdi-refresh" :loading="loading" @click="load">Tải lại</v-btn>
      <v-btn v-if="booking.canCancel" color="error" variant="tonal" prepend-icon="mdi-close" @click="openCancel">
        Huỷ đơn
      </v-btn>
    </div>

    <v-alert v-if="booking.status === 'Pending'" type="warning" variant="tonal" class="mb-4">
      Chưa có nhân viên nhận. Đơn tự hết hạn lúc {{ formatDateTime(booking.expiresAt) }}.
    </v-alert>
    <v-alert v-else-if="booking.status === 'Cancelled'" type="error" variant="tonal" class="mb-4">
      Đơn bị huỷ bởi {{ CANCELLED_BY_ADMIN_VIEW[booking.cancelledBy] ?? '—' }}.
      <div v-if="booking.cancelReason" class="mt-1">Lý do: {{ booking.cancelReason }}</div>
    </v-alert>
    <v-alert v-else-if="booking.status === 'InProgress'" type="info" variant="tonal" class="mb-4">
      Nhân viên đang làm nên không huỷ được nữa.
    </v-alert>

    <v-alert v-if="booking.canConfirmTransfer" type="info" variant="tonal" class="mb-4">
      Khách chuyển khoản {{ formatMoney(booking.totalPrice) }}, nội dung {{ booking.bookingCode }}. Kiểm tra tài khoản HomeClean rồi xác nhận.
      <div class="mt-3">
        <v-btn color="primary" variant="flat" @click="transferError = ''; transferOpen = true">Đã nhận tiền</v-btn>
      </div>
    </v-alert>

    <div class="detail">
      <div class="area-info">
        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Thông tin đơn</v-card-title>
          <v-divider />
          <v-card-text class="py-2">
            <InfoRow icon="mdi-broom" label="Dịch vụ">{{ booking.serviceName }}</InfoRow>
            <InfoRow icon="mdi-calendar-clock" label="Thời gian">{{ formatSchedule(booking.scheduledStart, booking.scheduledEnd) }}</InfoRow>
            <InfoRow icon="mdi-counter" label="Số lượng">{{ quantityUnitText(booking.pricingType, booking.quantity) }}</InfoRow>
            <InfoRow icon="mdi-map-marker-outline" label="Địa chỉ">{{ booking.addressDetail }}, {{ booking.districtName }}</InfoRow>
            <InfoRow icon="mdi-account-outline" label="Người liên hệ">{{ booking.contactName }} · {{ booking.contactPhone }}</InfoRow>
            <InfoRow v-if="booking.note" icon="mdi-note-text-outline" label="Ghi chú">{{ booking.note }}</InfoRow>
            <InfoRow icon="mdi-calendar-plus" label="Đặt lúc">{{ formatDateTime(booking.createdAt) }}</InfoRow>
            <InfoRow v-if="booking.acceptedAt" icon="mdi-account-check-outline" label="Nhận lúc">{{ formatDateTime(booking.acceptedAt) }}</InfoRow>
            <InfoRow v-if="booking.completedAt" icon="mdi-check-circle-outline" label="Hoàn thành lúc">{{ formatDateTime(booking.completedAt) }}</InfoRow>
            <MapBox v-if="place" :pin="place" :markers="workerMarkers" :height="280" label="Bản đồ nhà khách" class="my-3" />
          </v-card-text>
        </v-card>

        <v-card v-if="booking.status === 'Pending'" data-testid="nearest-workers">
          <v-card-title class="text-subtitle-1 font-weight-bold">Nhân viên gần nhất</v-card-title>
          <v-divider />
          <v-card-text>
            <v-alert v-if="nearestError" type="error" variant="tonal" density="compact">{{ nearestError }}</v-alert>
            <v-progress-linear v-else-if="!nearest" indeterminate color="primary" />
            <p v-else-if="!nearest.length" class="text-medium-emphasis mb-0">
              Không có nhân viên nào đang nhận được đơn này (đúng khu vực, không trùng giờ, không nợ ví quá mức).
            </p>
            <template v-else>
              <p class="text-body-2 text-medium-emphasis mb-3">
                Những người đang nhận được đơn này. Gọi điện nhắc họ vào nhận việc; hệ thống không tự giao.
                <template v-if="!place">Khách chưa ghim vị trí nên xếp theo điểm đánh giá.</template>
              </p>
              <div v-for="(w, i) in nearest" :key="w.userId" class="worker">
                <span class="order">{{ i + 1 }}</span>
                <div class="worker-info">
                  <div class="font-weight-bold">{{ w.fullName }}</div>
                  <div class="text-body-2 text-medium-emphasis">
                    <template v-if="w.distanceKm != null">Cách {{ formatKm(w.distanceKm) }}</template>
                    <template v-else-if="place">Chưa ghim nơi xuất phát</template>
                    <template v-if="place"> · </template>{{ w.reviewCount ? `${w.avgRating.toFixed(1)} ★` : 'Chưa có đánh giá' }} · {{ w.completedCount }} việc đã làm
                  </div>
                </div>
                <v-btn :href="`tel:${w.phone}`" prepend-icon="mdi-phone" variant="tonal" color="primary" size="small">{{ w.phone }}</v-btn>
              </div>
            </template>
          </v-card-text>
        </v-card>
      </div>

      <div class="area-side">
        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Khách hàng</v-card-title>
          <v-divider />
          <v-card-text>
            <div class="font-weight-bold">{{ booking.customerName }}</div>
            <div class="text-body-2">{{ booking.customerEmail }} · {{ booking.customerPhone }}</div>
            <v-btn
              variant="text" color="primary" size="small" class="px-0 mt-1"
              :to="{ name: 'admin-bookings', query: { customerId: booking.customerId, name: booking.customerName } }"
            >
              Các đơn khác của khách
            </v-btn>
          </v-card-text>
        </v-card>

        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Nhân viên</v-card-title>
          <v-divider />
          <v-card-text v-if="booking.workerId">
            <div class="font-weight-bold">{{ booking.workerName }}</div>
            <div class="text-body-2">{{ booking.workerPhone }}</div>
            <v-btn
              variant="text" color="primary" size="small" class="px-0 mt-1"
              :to="{ name: 'admin-bookings', query: { workerId: booking.workerId, name: booking.workerName } }"
            >
              Các việc khác của nhân viên
            </v-btn>
          </v-card-text>
          <v-card-text v-else class="text-medium-emphasis">Chưa có nhân viên.</v-card-text>
        </v-card>

        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Thanh toán</v-card-title>
          <v-divider />
          <v-card-text>
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Đơn giá</span><span>{{ formatMoney(booking.unitPrice) }}</span>
            </div>
            <div class="d-flex justify-space-between align-center mb-3">
              <span class="font-weight-bold">Tổng tiền</span>
              <span class="text-h6 text-primary font-weight-bold">{{ formatMoney(booking.totalPrice) }}</span>
            </div>
            <div v-if="booking.commissionAmount && !['Cancelled', 'Expired'].includes(booking.status)" class="d-flex justify-space-between mb-1">
              <span class="text-medium-emphasis">Hoa hồng HomeClean</span><span>{{ formatMoney(booking.commissionAmount) }}</span>
            </div>
            <div class="d-flex justify-space-between mb-1">
              <span class="text-medium-emphasis">Cách trả</span><span>{{ PAYMENT_METHODS[booking.paymentMethod] }}</span>
            </div>
            <div class="d-flex justify-space-between">
              <span class="text-medium-emphasis">Tình trạng</span>
              <span>{{ PAYMENT_STATUS[booking.paymentStatus] }}<template v-if="booking.paidAt"> ({{ formatDateTime(booking.paidAt) }})</template></span>
            </div>
          </v-card-text>
        </v-card>

        <v-card v-if="booking.review">
          <v-card-title class="text-subtitle-1 font-weight-bold">Đánh giá của khách</v-card-title>
          <v-divider />
          <v-card-text>
            <v-rating :model-value="booking.review.rating" readonly density="compact" color="amber" />
            <div v-if="booking.review.comment" class="mt-1" style="white-space: pre-line">{{ booking.review.comment }}</div>
            <div class="text-caption text-medium-emphasis mt-1">{{ formatDateTime(booking.review.createdAt) }}</div>
            <v-chip v-if="!booking.review.isVisible" color="warning" variant="tonal" size="small" class="mt-2">Đang ẩn</v-chip>
          </v-card-text>
        </v-card>
      </div>

      <div class="area-history">
        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Lịch sử trạng thái</v-card-title>
          <v-divider />
          <v-card-text>
            <!-- viewer rong: Admin thay ro "Khách" / "Nhân viên" / "Quản trị viên" -->
            <BookingHistory :history="booking.history" viewer="" />
          </v-card-text>
        </v-card>
      </div>
    </div>

    <FormDialog
      v-model="transferOpen"
      title="Đã nhận tiền chuyển khoản?"
      submit-text="Đã nhận tiền"
      cancel-text="Đóng"
      :loading="confirming"
      :error="transferError"
      @submit="submitTransfer"
    >
      <p class="mb-2">Xác nhận tài khoản HomeClean đã nhận {{ formatMoney(booking.totalPrice) }} của đơn {{ booking.bookingCode }}.</p>
      <p>
        Hoa hồng {{ formatMoney(booking.commissionAmount) }}, ví của {{ booking.workerName }} được cộng
        {{ formatMoney(booking.totalPrice - booking.commissionAmount) }}. Không hoàn tác được.
      </p>
    </FormDialog>

    <FormDialog
      v-model="cancelOpen"
      :title="`Huỷ đơn ${booking.bookingCode}?`"
      submit-text="Huỷ đơn"
      submit-color="error"
      cancel-text="Đóng"
      :loading="cancelling"
      :error="cancelError"
      @submit="submitCancel"
    >
      <p class="mb-3">
        Khách<template v-if="booking.workerId"> và nhân viên</template> sẽ thấy đơn ở trạng thái "Đã huỷ" kèm lý do bên dưới.
      </p>
      <v-textarea
        v-model="cancelReason"
        label="Lý do huỷ (bắt buộc)"
        rows="2"
        auto-grow
        counter="500"
        autofocus
        :rules="[rules.required('Vui lòng nhập lý do huỷ'), rules.minLength(5), rules.maxLength(500)]"
        :error-messages="cancelFieldErrors.reason"
      />
    </FormDialog>
  </template>
</template>

<style scoped>
.worker {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px 12px;
  padding: 10px 0;
}
.worker + .worker {
  border-top: 1px solid rgba(var(--v-border-color), var(--v-border-opacity));
}
.worker-info {
  flex: 1 1 180px;
  min-width: 0;
}
.order {
  display: grid;
  place-items: center;
  width: 28px;
  height: 28px;
  border-radius: 50%;
  font-size: 0.8125rem;
  font-weight: 700;
  color: #fff;
  background: rgb(var(--v-theme-primary));
}
.detail,
.detail > div {
  display: grid;
  gap: 16px;
  align-content: start;
  min-width: 0;
}
@media (min-width: 960px) {
  .detail {
    grid-template-columns: 7fr 5fr;
    grid-template-areas: 'info side' 'history side';
    grid-template-rows: auto 1fr;
    gap: 20px;
  }
  .area-info { grid-area: info; }
  .area-side { grid-area: side; }
  .area-history { grid-area: history; }
}
</style>
