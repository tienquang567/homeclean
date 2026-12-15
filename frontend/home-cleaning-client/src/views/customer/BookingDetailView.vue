<script setup>
import { computed, defineAsyncComponent, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import BookingHistory from '../../components/common/BookingHistory.vue'
import FormDialog from '../../components/common/FormDialog.vue'
import InfoRow from '../../components/common/InfoRow.vue'
import { useNotifyStore } from '../../stores/notify'
import { cancelMyBooking, getMyBooking, reviewBooking } from '../../services/bookingApi'
import { getErrorCode, getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { toPoint } from '../../utils/geo'
import { rules } from '../../utils/validators'
import { pageTitle } from '../../utils/brand'
import {
  CANCELLED_BY, PAYMENT_METHODS, PAYMENT_STATUS, bookingStatus, formatDateTime, formatMoney,
  formatSchedule, quantityUnitText,
} from '../../utils/labels'

// Chi tiet don cua khach (BK-02, BK-03; D41, D42). Thong tin nhan vien chi co khi da co nguoi nhan.
const MapBox = defineAsyncComponent(() => import('../../components/map/MapBox.vue'))
const route = useRoute()
const notify = useNotifyStore()

const booking = ref(null)
const loading = ref(true)
const notFound = ref(false)
const error = ref('')

async function load() {
  loading.value = true
  error.value = ''
  notFound.value = false
  try {
    booking.value = await getMyBooking(route.params.id)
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

const place = computed(() => toPoint(booking.value?.latitude, booking.value?.longitude))
const status = computed(() => bookingStatus(booking.value?.status))
const isPending = computed(() => booking.value?.status === 'Pending')
const isConfirmed = computed(() => booking.value?.status === 'Confirmed')
// Da co nguoi nhan nhung con < 4h -> khong tu huy duoc, huong dan lien he
const tooLateToCancel = computed(() => isConfirmed.value && !booking.value.canCancel)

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
    booking.value = await cancelMyBooking(booking.value.id, cancelReason.value)
    cancelOpen.value = false
    notify.success('Đã huỷ đơn.')
  } catch (e) {
    cancelError.value = getErrorMessage(e)
    cancelFieldErrors.value = getFieldErrors(e)
    // Don vua doi trang thai (nhan vien vua nhan, het han...) -> tai lai de thay trang thai moi
    if (e?.response?.status === 409) {
      getMyBooking(booking.value.id).then((b) => { booking.value = b }).catch(() => {})
    }
  } finally {
    cancelling.value = false
  }
}

// ----- Danh gia nhan vien (RV-01, D48): don hoan thanh, trong 14 ngay, moi don mot lan -----
const reviewForm = ref({ rating: 0, comment: '' })
const reviewing = ref(false)
const reviewError = ref('')
const RATING_TEXT = ['', 'Rất tệ', 'Chưa tốt', 'Bình thường', 'Tốt', 'Rất tốt']

// Tren dien thoai khung danh gia nam cuoi trang -> nut o dau trang cuon toi do
function scrollToReview() {
  document.querySelector('[data-testid=review-card]')?.scrollIntoView({ behavior: 'smooth', block: 'center' })
}

async function submitReview() {
  if (!reviewForm.value.rating) {
    reviewError.value = 'Vui lòng chọn số sao.'
    return
  }
  reviewing.value = true
  reviewError.value = ''
  try {
    await reviewBooking(booking.value.id, reviewForm.value)
    notify.success('Cảm ơn bạn đã đánh giá!')
    booking.value = await getMyBooking(booking.value.id) // lay lai diem moi cua nhan vien
  } catch (e) {
    reviewError.value = getErrorMessage(e)
    if (e?.response?.status === 409) getMyBooking(booking.value.id).then((b) => { booking.value = b }).catch(() => {})
  } finally {
    reviewing.value = false
  }
}
</script>

<template>
  <v-btn variant="text" prepend-icon="mdi-arrow-left" class="mb-2 px-0" :to="{ name: 'customer-bookings' }">
    Đơn của tôi
  </v-btn>

  <v-progress-linear v-if="loading && !booking" indeterminate color="primary" />

  <v-sheet v-else-if="notFound" class="text-center py-12" color="grey-lighten-4" rounded>
    <v-icon icon="mdi-file-search-outline" size="48" color="grey" />
    <p class="mt-3 mb-4">Không tìm thấy đơn này.</p>
    <v-btn color="primary" variant="tonal" :to="{ name: 'customer-bookings' }">Về danh sách đơn</v-btn>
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

    <!-- Thong bao theo trang thai -->
    <v-alert v-if="isPending" type="warning" variant="tonal" class="mb-4" icon="mdi-account-search-outline">
      Đang tìm nhân viên cho bạn. Khi có người nhận, tên và số điện thoại của nhân viên sẽ hiện ở đây.
      <div class="text-caption mt-1">
        Nếu đến {{ formatDateTime(booking.expiresAt) }} chưa có ai nhận, đơn sẽ tự hết hạn (bạn không mất phí).
      </div>
    </v-alert>
    <v-alert v-else-if="isConfirmed && booking.canCancel" type="success" variant="tonal" class="mb-4">
      Đã có nhân viên nhận đơn. Bạn vẫn có thể tự huỷ trước {{ formatDateTime(booking.cancelDeadline) }}.
    </v-alert>
    <v-alert v-else-if="tooLateToCancel" type="warning" variant="tonal" class="mb-4">
      Còn dưới 4 giờ đến giờ hẹn nên không tự huỷ được nữa. Nếu có việc gấp, vui lòng gọi nhân viên hoặc liên hệ quản trị viên.
    </v-alert>
    <v-alert v-else-if="booking.status === 'Cancelled'" type="error" variant="tonal" class="mb-4">
      Đơn đã bị huỷ bởi {{ CANCELLED_BY[booking.cancelledBy] ?? '—' }}.
      <div v-if="booking.cancelReason" class="mt-1">Lý do: {{ booking.cancelReason }}</div>
    </v-alert>
    <v-alert v-else-if="booking.canReview" type="success" variant="tonal" class="mb-4" icon="mdi-star-outline">
      Đơn đã hoàn thành. Hãy đánh giá nhân viên trước {{ formatDateTime(booking.reviewDeadline) }} để giúp các khách khác nhé.
      <div class="mt-2"><v-btn variant="tonal" size="small" @click="scrollToReview">Đánh giá</v-btn></div>
    </v-alert>
    <v-alert v-else-if="booking.status === 'Expired'" type="warning" variant="tonal" class="mb-4">
      Chưa có nhân viên nhận đơn trong thời hạn nên đơn đã hết hạn. Bạn có thể đặt lại vào giờ khác.
      <div class="mt-2">
        <v-btn variant="tonal" size="small" :to="{ name: 'customer-book', params: { serviceId: booking.serviceId } }">Đặt lại</v-btn>
      </div>
    </v-alert>

    <!-- May tinh: 2 cot. Dien thoai: thong tin -> nhan vien / thanh toan -> lich su -->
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
            <MapBox v-if="place" :pin="place" :height="220" label="Bản đồ nhà bạn" class="my-3" />
          </v-card-text>
        </v-card>
      </div>

      <div class="area-side">
        <!-- Danh gia: chi don da hoan thanh -->
        <v-card v-if="booking.status === 'Completed'" data-testid="review-card">
          <v-card-title class="text-subtitle-1 font-weight-bold">Đánh giá nhân viên</v-card-title>
          <v-divider />
          <v-card-text v-if="booking.review">
            <v-rating :model-value="booking.review.rating" readonly density="compact" color="amber" />
            <div v-if="booking.review.comment" class="mt-1" style="white-space: pre-line">{{ booking.review.comment }}</div>
            <div class="text-caption text-medium-emphasis mt-1">Bạn đánh giá lúc {{ formatDateTime(booking.review.createdAt) }}</div>
            <v-alert v-if="!booking.review.isVisible" type="warning" variant="tonal" density="compact" class="mt-3">
              Đánh giá này đã bị quản trị viên ẩn nên không tính vào điểm của nhân viên.
            </v-alert>
          </v-card-text>
          <v-card-text v-else-if="booking.canReview">
            <v-alert v-if="reviewError" type="error" variant="tonal" density="compact" class="mb-3">{{ reviewError }}</v-alert>
            <div class="d-flex align-center flex-wrap ga-2">
              <v-rating v-model="reviewForm.rating" hover color="amber" active-color="amber" :disabled="reviewing" />
              <span class="text-body-2 text-medium-emphasis">{{ RATING_TEXT[reviewForm.rating] }}</span>
            </div>
            <v-textarea
              v-model="reviewForm.comment" label="Nhận xét (không bắt buộc)" rows="2" auto-grow class="mt-2"
              counter="1000" maxlength="1000" :disabled="reviewing"
            />
            <div class="d-flex align-center flex-wrap ga-2">
              <span class="text-caption text-medium-emphasis">Hạn đánh giá: {{ formatDateTime(booking.reviewDeadline) }}</span>
              <v-spacer />
              <v-btn color="primary" variant="flat" prepend-icon="mdi-star" :loading="reviewing" @click="submitReview">
                Gửi đánh giá
              </v-btn>
            </div>
          </v-card-text>
          <v-card-text v-else class="text-medium-emphasis">
            Đã quá hạn đánh giá (14 ngày sau khi hoàn thành).
          </v-card-text>
        </v-card>

        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Nhân viên</v-card-title>
          <v-divider />
          <v-card-text v-if="booking.worker">
            <div class="d-flex align-center mb-3">
              <v-avatar color="primary" variant="tonal" class="mr-3"><v-icon icon="mdi-account" /></v-avatar>
              <div>
                <div class="font-weight-bold">{{ booking.worker.fullName }}</div>
                <div class="text-caption text-medium-emphasis">
                  <template v-if="booking.worker.reviewCount">
                    <v-icon icon="mdi-star" color="amber" size="small" />
                    {{ booking.worker.avgRating.toFixed(1) }} ({{ booking.worker.reviewCount }} đánh giá) ·
                  </template>
                  {{ booking.worker.completedCount }} việc đã làm
                </div>
              </div>
            </div>
            <v-btn :href="`tel:${booking.worker.phone}`" prepend-icon="mdi-phone" variant="tonal" color="primary" block>
              {{ booking.worker.phone }}
            </v-btn>
          </v-card-text>
          <v-card-text v-else class="text-medium-emphasis">
            {{ isPending ? 'Chưa có nhân viên nhận đơn.' : 'Không có thông tin nhân viên.' }}
          </v-card-text>
        </v-card>

        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Thanh toán</v-card-title>
          <v-divider />
          <v-card-text>
            <v-alert v-if="booking.transferBankInfo" type="info" variant="tonal" density="compact" class="mb-4" title="Chuyển khoản cho HomeClean">
              <div>{{ booking.transferBankInfo }}</div>
              <div>Nội dung: <strong>{{ booking.bookingCode }}</strong></div>
              <div class="text-caption mt-1">Chuyển sau khi xong việc. Đơn đổi thành "Đã thanh toán" khi HomeClean nhận được tiền.</div>
            </v-alert>
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Đơn giá</span><span>{{ formatMoney(booking.unitPrice) }}</span>
            </div>
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Số lượng</span><span>{{ quantityUnitText(booking.pricingType, booking.quantity) }}</span>
            </div>
            <div class="d-flex justify-space-between align-center mb-3">
              <span class="font-weight-bold">Tổng tiền</span>
              <span class="text-h6 text-primary font-weight-bold">{{ formatMoney(booking.totalPrice) }}</span>
            </div>
            <div class="d-flex justify-space-between mb-1">
              <span class="text-medium-emphasis">Cách trả</span><span>{{ PAYMENT_METHODS[booking.paymentMethod] }}</span>
            </div>
            <div class="d-flex justify-space-between">
              <span class="text-medium-emphasis">Tình trạng</span><span>{{ PAYMENT_STATUS[booking.paymentStatus] }}</span>
            </div>
          </v-card-text>
        </v-card>
      </div>

      <div class="area-history">
        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Lịch sử trạng thái</v-card-title>
          <v-divider />
          <v-card-text>
            <BookingHistory :history="booking.history" viewer="Customer" />
          </v-card-text>
        </v-card>
      </div>
    </div>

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
        <template v-if="isConfirmed">Đơn đã có nhân viên nhận. Sau khi huỷ, nhân viên sẽ thấy đơn ở trạng thái "Đã huỷ".</template>
        <template v-else>Đơn sẽ không còn hiện cho nhân viên nữa.</template>
      </p>
      <v-textarea
        v-model="cancelReason"
        label="Lý do huỷ (không bắt buộc)"
        rows="2"
        auto-grow
        counter="500"
        :rules="[rules.maxLength(500)]"
        :error-messages="cancelFieldErrors.reason"
      />
    </FormDialog>
  </template>
</template>

<style scoped>
.detail {
  display: grid;
  gap: 16px;
}
.detail > div {
  min-width: 0;
}
.area-side {
  display: grid;
  gap: 16px;
  align-content: start;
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
