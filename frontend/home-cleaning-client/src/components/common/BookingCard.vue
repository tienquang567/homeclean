<script setup>
import { computed } from 'vue'
import {
  PAYMENT_STATUS, bookingStatus, formatMoney, formatSchedule, jobStatus, quantityUnitText,
} from '../../utils/labels'

// The mot don trong danh sach cua khach / nhan vien (D54). Ca the la mot lien ket sang trang chi tiet.
// viewer = 'Worker': chu trang thai theo phia nhan vien, hien ten khach, nhac don chua thu tien.
// viewer = 'Admin': hien ca khach va nhan vien.
const props = defineProps({
  booking: { type: Object, required: true },
  viewer: { type: String, default: 'Customer' },
})

const isWorker = computed(() => props.viewer === 'Worker')
const status = computed(() => (isWorker.value ? jobStatus : bookingStatus)(props.booking.status))
const person = computed(() => {
  const b = props.booking
  if (props.viewer === 'Admin') return `${b.customerName} → ${b.workerName ?? 'chưa có nhân viên'}`
  return isWorker.value ? b.contactName : b.workerName
})
const DETAIL_ROUTES = { Customer: 'customer-booking-detail', Worker: 'worker-my-job-detail', Admin: 'admin-booking-detail' }
const to = computed(() => ({
  name: DETAIL_ROUTES[props.viewer],
  params: { id: props.booking.id },
}))
const unpaid = computed(() => isWorker.value && props.booking.status === 'Completed' && props.booking.paymentStatus === 'Unpaid')
</script>

<template>
  <v-card
    class="booking-card"
    :to="to"
    data-testid="booking-card"
  >
    <div class="d-flex flex-wrap align-center justify-space-between ga-2 text-caption">
      <span class="text-medium-emphasis">
        <span class="code">{{ booking.bookingCode }}</span>
        <template v-if="booking.paymentStatus === 'Paid'"> · {{ PAYMENT_STATUS.Paid }}</template>
        <template v-if="unpaid"> · <span class="text-warning font-weight-bold">{{ booking.paymentMethod === 'Cash' ? 'Chưa thu tiền' : 'Chờ khách chuyển khoản' }}</span></template>
      </span>
      <v-chip
        :color="status.color"
        :prepend-icon="status.icon"
        variant="tonal"
        size="small"
      >
        {{ status.text }}
      </v-chip>
    </div>
    <v-divider class="my-3" />
    <div class="body">
      <div class="info">
        <div class="text-subtitle-1 font-weight-bold mb-1">{{ booking.serviceName }}</div>
        <div class="line"><v-icon icon="mdi-calendar-clock" size="16" />{{ formatSchedule(booking.scheduledStart, booking.scheduledEnd) }}</div>
        <div class="line"><v-icon icon="mdi-map-marker-outline" size="16" />{{ booking.districtName }}</div>
        <div v-if="person" class="line"><v-icon icon="mdi-account-outline" size="16" />{{ person }}</div>
      </div>
      <div class="price">
        <div>
          <div class="text-h6 text-no-wrap">{{ formatMoney(booking.totalPrice) }}</div>
          <div v-if="booking.pricingType" class="text-caption text-medium-emphasis">{{ quantityUnitText(booking.pricingType, booking.quantity) }}</div>
        </div>
        <span class="text-body-2 font-weight-medium text-primary text-no-wrap">
          Xem chi tiết<v-icon icon="mdi-chevron-right" size="18" />
        </span>
      </div>
    </div>
  </v-card>
</template>

<style scoped>
.booking-card {
  padding: 16px 20px;
  font-variant-numeric: tabular-nums;
}
.booking-card:hover {
  border-color: rgb(var(--v-theme-primary));
}
.code {
  font-weight: 600;
  color: rgb(var(--v-theme-ink));
}
.body {
  display: flex;
  justify-content: space-between;
  gap: 16px;
}
.info {
  min-width: 0;
}
.line {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  font-size: 0.875rem;
  color: rgb(var(--v-theme-secondary));
  margin-top: 4px;
}
.line .v-icon {
  margin-top: 2px;
  opacity: 0.7;
}
.price {
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  align-items: flex-end;
  text-align: right;
}
@media (max-width: 599px) {
  .booking-card {
    padding: 14px 16px;
  }
  .body {
    flex-direction: column;
    gap: 12px;
  }
  .price {
    flex-direction: row;
    align-items: flex-end;
    text-align: left;
  }
}
</style>
