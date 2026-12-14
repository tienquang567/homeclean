<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import FormDialog from '../../components/common/FormDialog.vue'
import { useNotifyStore } from '../../stores/notify'
import { cancelMyBooking, getMyBooking } from '../../services/bookingApi'
import { getErrorCode, getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { rules } from '../../utils/validators'
import {
  CANCELLED_BY, PAYMENT_METHODS, PAYMENT_STATUS, actorText, bookingStatus, formatDateTime, formatMoney,
  formatSchedule, quantityUnitText,
} from '../../utils/labels'

// Chi tiet don cua khach (BK-02, BK-03; D41, D42). Thong tin nhan vien chi co khi da co nguoi nhan.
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
    document.title = `Đơn ${booking.value.bookingCode} · Dọn dẹp tại nhà`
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
    <div class="d-flex align-center flex-wrap ga-2 mb-4">
      <h1 class="text-h5">Đơn {{ booking.bookingCode }}</h1>
      <v-chip :color="status.color" :prepend-icon="status.icon" variant="tonal">{{ status.text }}</v-chip>
      <v-spacer />
      <v-btn variant="text" prepend-icon="mdi-refresh" :loading="loading" @click="load">Tải lại</v-btn>
      <v-btn v-if="booking.canCancel" color="error" variant="tonal" prepend-icon="mdi-close" @click="openCancel">
        Huỷ đơn
      </v-btn>
    </div>

    <!-- Thong bao theo trang thai -->
    <v-alert v-if="isPending" type="info" variant="tonal" class="mb-4" icon="mdi-account-search-outline">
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
    <v-alert v-else-if="booking.status === 'Expired'" type="warning" variant="tonal" class="mb-4">
      Chưa có nhân viên nhận đơn trong thời hạn nên đơn đã hết hạn. Bạn có thể đặt lại vào giờ khác.
      <template #append>
        <v-btn variant="tonal" :to="{ name: 'customer-book', params: { serviceId: booking.serviceId } }">Đặt lại</v-btn>
      </template>
    </v-alert>

    <v-row>
      <v-col cols="12" md="7">
        <v-card class="mb-4">
          <v-card-title class="text-subtitle-1 font-weight-bold">Thông tin đơn</v-card-title>
          <v-divider />
          <v-list density="compact">
            <v-list-item prepend-icon="mdi-broom" title="Dịch vụ" :subtitle="booking.serviceName" />
            <v-list-item prepend-icon="mdi-calendar-clock" title="Thời gian" :subtitle="formatSchedule(booking.scheduledStart, booking.scheduledEnd)" />
            <v-list-item prepend-icon="mdi-counter" title="Số lượng" :subtitle="quantityUnitText(booking.pricingType, booking.quantity)" />
            <v-list-item prepend-icon="mdi-map-marker-outline" title="Địa chỉ" :subtitle="`${booking.addressDetail}, ${booking.districtName}`" />
            <v-list-item prepend-icon="mdi-account-outline" title="Người liên hệ" :subtitle="`${booking.contactName} · ${booking.contactPhone}`" />
            <v-list-item v-if="booking.note" prepend-icon="mdi-note-text-outline" title="Ghi chú">
              <v-list-item-subtitle style="white-space: pre-line; -webkit-line-clamp: unset">{{ booking.note }}</v-list-item-subtitle>
            </v-list-item>
            <v-list-item prepend-icon="mdi-calendar-plus" title="Đặt lúc" :subtitle="formatDateTime(booking.createdAt)" />
          </v-list>
        </v-card>

        <v-card>
          <v-card-title class="text-subtitle-1 font-weight-bold">Lịch sử trạng thái</v-card-title>
          <v-divider />
          <v-card-text>
            <v-timeline side="end" density="compact" align="start" truncate-line="both">
              <v-timeline-item
                v-for="(h, i) in booking.history"
                :key="i"
                :dot-color="bookingStatus(h.newStatus).color"
                size="small"
              >
                <div class="font-weight-medium">{{ bookingStatus(h.newStatus).text }}</div>
                <div class="text-caption text-medium-emphasis">
                  {{ formatDateTime(h.createdAt) }} · {{ actorText(h.changedByRole) }}
                </div>
                <div v-if="h.note" class="text-body-2">{{ h.note }}</div>
              </v-timeline-item>
            </v-timeline>
          </v-card-text>
        </v-card>
      </v-col>

      <v-col cols="12" md="5">
        <v-card class="mb-4">
          <v-card-title class="text-subtitle-1 font-weight-bold">Thanh toán</v-card-title>
          <v-divider />
          <v-card-text>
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
            <v-alert v-if="booking.worker.bankInfo" type="info" variant="tonal" density="compact" class="mt-3" title="Chuyển khoản cho nhân viên">
              {{ booking.worker.bankInfo }}
            </v-alert>
          </v-card-text>
          <v-card-text v-else class="text-medium-emphasis">
            {{ isPending ? 'Chưa có nhân viên nhận đơn.' : 'Không có thông tin nhân viên.' }}
          </v-card-text>
        </v-card>
      </v-col>
    </v-row>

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
