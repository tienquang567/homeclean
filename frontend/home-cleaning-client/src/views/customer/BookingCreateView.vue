<script setup>
import { computed, onBeforeUnmount, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import ServiceImage from '../../components/common/ServiceImage.vue'
import LocationPicker from '../../components/map/LocationPicker.vue'
import { useAuthStore } from '../../stores/auth'
import { useNotifyStore } from '../../stores/notify'
import { getDistricts, getService } from '../../services/catalogApi'
import { createBooking, getNearbyWorkers, quoteBooking } from '../../services/bookingApi'
import { getErrorCode, getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { districtCenter, formatKm } from '../../utils/geo'
import { rules } from '../../utils/validators'
import { pageTitle } from '../../utils/brand'
import {
  PAYMENT_METHODS, PRICING_TYPES, formatDateTime, formatMinutes, formatMoney, formatSchedule,
  priceText, quantityText, quantityUnitText, vnDateString,
} from '../../utils/labels'

// Dat lich (BK-01, D40). Khach chi chon dich vu + gio + dia chi; KHONG chon nhan vien.
// Gia, gio ket thuc, han cho nhan do server tinh (goi /bookings/quote moi khi doi gio/so luong).
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const notify = useNotifyStore()

// Khop voi muc "Booking" trong appsettings (D40): 06:00-21:00, moc 30 phut, dat truoc >= 3 gio, toi da 30 ngay
const DAY_START = 6 * 60
const DAY_END = 21 * 60
const SLOT = 30
const MIN_LEAD_MS = 3 * 3600_000
const MAX_DAYS = 30

const service = ref(null)
const districts = ref([])
const loading = ref(true)
const loadError = ref('')
const notFound = ref(false)

const formRef = ref(null)
const form = reactive({
  serviceId: Number(route.params.serviceId),
  districtId: null,
  date: vnDateString(1),
  time: null,
  quantity: null,
  addressDetail: auth.user?.address ?? '',
  contactName: auth.user?.fullName ?? '',
  contactPhone: auth.user?.phone ?? '',
  note: '',
  location: null, // { lat, lng }, khong bat buoc (D57)
  paymentMethod: 'Cash',
})

async function load() {
  loading.value = true
  loadError.value = ''
  notFound.value = false
  try {
    const [s, d] = await Promise.all([getService(form.serviceId), getDistricts()])
    service.value = s
    districts.value = d
    // Khu vuc chon san tu trang chu (?districtId=); khong co trong danh sach thi bo qua
    const preset = Number(route.query.districtId)
    if (!form.districtId && d.some((x) => x.id === preset)) form.districtId = preset
    form.quantity = s.pricingType === 'Fixed' ? null : s.minQuantity
    document.title = pageTitle(`Đặt lịch: ${s.name}`)
  } catch (e) {
    if (getErrorCode(e) === 'NOT_FOUND') notFound.value = true
    else loadError.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}
load()

const isFixed = computed(() => service.value?.pricingType === 'Fixed')
const unit = computed(() => PRICING_TYPES[service.value?.pricingType]?.unit ?? '')
const quantityStep = computed(() => (service.value?.pricingType === 'PerHour' ? 0.5 : 1))

// Nut − / +: moi lan bam 30 phut (theo gio) hoac 5 m², khong vuot gioi han cua dich vu. Van go so truc tiep duoc.
function changeQuantity(direction) {
  const s = service.value
  const next = (Number(form.quantity) || 0) + direction * (s.pricingType === 'PerHour' ? 0.5 : 5)
  form.quantity = Math.min(s.maxQuantity, Math.max(s.minQuantity, next))
}

// Thoi luong uoc tinh o trinh duyet chi de an bot cac gio chac chan qua 21:00; server van kiem tra lai
const estimatedMinutes = computed(() => {
  const s = service.value
  if (!s) return 0
  const qty = isFixed.value ? 1 : Number(form.quantity) || 0
  return Math.ceil(s.durationMinutes * qty)
})

const minDate = vnDateString(0)
const maxDate = vnDateString(MAX_DAYS)

const timeSlots = computed(() => {
  const slots = []
  if (!form.date) return slots
  const earliest = Date.now() + MIN_LEAD_MS
  for (let m = DAY_START; m < DAY_END; m += SLOT) {
    if (m + estimatedMinutes.value > DAY_END) break
    const value = `${String(Math.floor(m / 60)).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`
    if (new Date(`${form.date}T${value}:00+07:00`).getTime() < earliest) continue
    slots.push(value)
  }
  return slots
})

const quantityRules = computed(() => {
  const s = service.value
  if (!s || isFixed.value) return []
  return [
    rules.required('Vui lòng nhập số lượng'),
    (v) => {
      const n = Number(v)
      if (Number.isNaN(n)) return 'Số lượng không hợp lệ'
      if (n < s.minQuantity || n > s.maxQuantity) return `${quantityText(s)}`
      if (s.pricingType === 'PerHour' && !Number.isInteger(n * 2)) return 'Số giờ phải là bội số của 0,5 (ví dụ 2 hoặc 2,5)'
      if (s.pricingType === 'PerSqm' && !Number.isInteger(n)) return 'Diện tích phải là số nguyên'
      return true
    },
  ]
})

const dateRules = [
  rules.required('Vui lòng chọn ngày'),
  (v) => (v >= minDate && v <= maxDate) || `Chọn ngày từ hôm nay đến ${MAX_DAYS} ngày tới`,
]

// ----- Tinh thu gia (quote) -----
const quote = ref(null)
const quoteError = ref('')
const quoteErrorCode = ref('')
const quoting = ref(false)
let quoteTimer
let quoteSeq = 0

function scheduleQuote() {
  clearTimeout(quoteTimer)
  quote.value = null
  quoteError.value = ''
  quoteErrorCode.value = ''
  if (!service.value || !form.date || !form.time) return
  if (!isFixed.value && (form.quantity === '' || form.quantity == null)) return
  quoteTimer = setTimeout(runQuote, 350)
}

async function runQuote() {
  const seq = ++quoteSeq
  quoting.value = true
  try {
    const result = await quoteBooking(form)
    if (seq === quoteSeq) quote.value = result
  } catch (e) {
    if (seq !== quoteSeq) return
    quoteError.value = getErrorMessage(e)
    quoteErrorCode.value = getErrorCode(e) ?? ''
  } finally {
    if (seq === quoteSeq) quoting.value = false
  }
}

watch(() => [form.date, form.time, form.quantity, service.value?.id], scheduleQuote)
onBeforeUnmount(() => clearTimeout(quoteTimer))

// ----- Nhan vien gan nha (D57): chi la goi y, loi thi an di, khong chan dat lich -----
const districtName = computed(() => districts.value.find((d) => d.id === form.districtId)?.name)
const mapFocus = computed(() => districtCenter(districtName.value))
const nearby = ref(null)
let nearbySeq = 0

watch(() => [form.districtId, form.location], async () => {
  const seq = ++nearbySeq
  nearby.value = null
  if (!form.districtId || !form.location) return
  try {
    const result = await getNearbyWorkers(form.districtId, form.location)
    if (seq === nearbySeq) nearby.value = result
  } catch { /* goi y khong bat buoc */ }
})

const nearbyText = computed(() => {
  const n = nearby.value
  if (!n) return ''
  if (n.withinRadius) return `Có ${n.withinRadius} nhân viên trong vòng ${formatKm(n.radiusKm)}, người gần nhất cách khoảng ${formatKm(n.nearestKm)}.`
  if (n.inDistrict) return `Có ${n.inDistrict} nhân viên nhận việc ở ${districtName.value}.`
  return `Hiện chưa có nhân viên nào nhận việc ở ${districtName.value}. Bạn vẫn đặt được, đơn sẽ tự hết hạn nếu không ai nhận.`
})

// ----- Gui don -----
const saving = ref(false)
const submitError = ref('')
const submitErrorCode = ref('')
const fieldErrors = ref({})

async function submit() {
  submitError.value = ''
  submitErrorCode.value = ''
  fieldErrors.value = {}
  const { valid } = await formRef.value.validate()
  if (!valid) return
  if (!form.time) {
    submitError.value = 'Vui lòng chọn giờ bắt đầu.'
    return
  }
  saving.value = true
  try {
    const booking = await createBooking(form)
    notify.success(`Đã đặt lịch, mã đơn ${booking.bookingCode}. Hệ thống đang tìm nhân viên cho bạn.`)
    router.push({ name: 'customer-booking-detail', params: { id: booking.id } })
  } catch (e) {
    submitError.value = getErrorMessage(e)
    submitErrorCode.value = getErrorCode(e) ?? ''
    fieldErrors.value = getFieldErrors(e)
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <v-btn
    variant="text"
    prepend-icon="mdi-arrow-left"
    class="mb-2 px-0"
    :to="{ name: 'service-detail', params: { id: form.serviceId } }"
  >
    Quay lại dịch vụ
  </v-btn>
  <h1 class="text-h5">Đặt lịch dọn dẹp</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">
    <template v-if="service">{{ service.name }} · {{ priceText(service) }}</template>
    <template v-else>Chọn giờ và địa chỉ, hệ thống sẽ tìm nhân viên cho bạn.</template>
  </p>

  <v-progress-linear v-if="loading" indeterminate color="primary" />

  <v-sheet v-else-if="notFound" class="text-center py-12" color="grey-lighten-4" rounded>
    <v-icon icon="mdi-broom" size="48" color="grey" />
    <p class="mt-3 mb-4">Dịch vụ không tồn tại hoặc đã ngừng cung cấp.</p>
    <v-btn color="primary" variant="tonal" :to="{ name: 'services' }">Xem dịch vụ khác</v-btn>
  </v-sheet>

  <v-alert v-else-if="loadError" type="error" variant="tonal">
    {{ loadError }}
    <template #append><v-btn variant="text" @click="load">Thử lại</v-btn></template>
  </v-alert>

  <v-row v-else-if="service">
    <!-- Form -->
    <v-col cols="12" md="7">
      <v-form ref="formRef" @submit.prevent="submit">
        <v-card class="mb-4">
          <h2 class="step"><span>1</span>Thời gian</h2>
          <v-card-text class="pt-2">
            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="form.date"
                  type="date"
                  label="Ngày làm"
                  :min="minDate"
                  :max="maxDate"
                  :rules="dateRules"
                />
              </v-col>
              <v-col cols="12" sm="6">
                <v-select
                  v-model="form.time"
                  :items="timeSlots"
                  label="Giờ bắt đầu"
                  prepend-inner-icon="mdi-clock-outline"
                  :rules="[rules.required('Vui lòng chọn giờ bắt đầu')]"
                  :no-data-text="'Ngày này không còn giờ phù hợp, hãy chọn ngày khác'"
                  :error-messages="fieldErrors.scheduledStart"
                />
              </v-col>
              <v-col v-if="!isFixed" cols="12" sm="6">
                <v-text-field
                  v-model="form.quantity"
                  type="number"
                  :label="`Số ${unit}`"
                  class="quantity"
                  :min="service.minQuantity"
                  :max="service.maxQuantity"
                  :step="quantityStep"
                  :hint="quantityText(service)"
                  persistent-hint
                  :rules="quantityRules"
                  :error-messages="fieldErrors.quantity"
                >
                  <template #prepend>
                    <v-btn
                      icon="mdi-minus" variant="outlined" size="44" aria-label="Giảm số lượng"
                      :disabled="Number(form.quantity) <= service.minQuantity" @click="changeQuantity(-1)"
                    />
                  </template>
                  <template #append>
                    <v-btn
                      icon="mdi-plus" variant="outlined" size="44" aria-label="Tăng số lượng"
                      :disabled="Number(form.quantity) >= service.maxQuantity" @click="changeQuantity(1)"
                    />
                  </template>
                </v-text-field>
              </v-col>
            </v-row>
            <p class="text-caption text-medium-emphasis mt-2 mb-0">
              Nhận làm từ 06:00 đến 21:00, đặt trước ít nhất 3 giờ và tối đa 30 ngày.
            </p>
          </v-card-text>
        </v-card>

        <v-card class="mb-4">
          <h2 class="step"><span>2</span>Địa chỉ và liên hệ</h2>
          <v-card-text class="pt-2">
            <v-select
              v-model="form.districtId"
              :items="districts"
              item-title="name"
              item-value="id"
              label="Quận"
              prepend-inner-icon="mdi-map-marker-outline"
              :rules="[rules.required('Vui lòng chọn quận')]"
              :error-messages="fieldErrors.districtId"
            />
            <v-text-field
              v-model="form.addressDetail"
              label="Địa chỉ cụ thể (số nhà, ngõ, đường)"
              counter="300"
              hint="Địa chỉ cụ thể và số điện thoại chỉ hiện với nhân viên đã nhận đơn của bạn."
              persistent-hint
              class="mb-4"
              :rules="[rules.required('Vui lòng nhập địa chỉ'), rules.minLength(5), rules.maxLength(300)]"
              :error-messages="fieldErrors.addressDetail"
            />
            <div class="mb-6">
              <div class="font-weight-medium">Ghim nhà trên bản đồ (không bắt buộc)</div>
              <p class="text-body-2 text-medium-emphasis mb-2">
                Bấm vào bản đồ đúng chỗ nhà bạn để nhân viên ở gần thấy đơn trước và dễ tìm đường.
              </p>
              <LocationPicker v-model="form.location" :focus="mapFocus" label="Bản đồ ghim vị trí nhà" :error-messages="fieldErrors.latitude" />
              <v-alert v-if="nearbyText" :type="nearby.inDistrict ? 'success' : 'warning'" variant="tonal" density="compact" class="mt-3" data-testid="nearby">
                {{ nearbyText }}
              </v-alert>
            </div>
            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="form.contactName"
                  label="Tên người liên hệ"
                  :rules="[rules.required('Vui lòng nhập tên'), rules.minLength(2), rules.maxLength(100)]"
                  :error-messages="fieldErrors.contactName"
                />
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="form.contactPhone"
                  label="Số điện thoại liên hệ"
                  type="tel"
                  :rules="[rules.required('Vui lòng nhập số điện thoại'), rules.phone]"
                  :error-messages="fieldErrors.contactPhone"
                />
              </v-col>
            </v-row>
            <v-textarea
              v-model="form.note"
              label="Ghi chú (không bắt buộc)"
              placeholder="Ví dụ: nhà có thú cưng, cần mang thêm khăn lau kính..."
              rows="2"
              auto-grow
              counter="1000"
              :rules="[rules.maxLength(1000)]"
              :error-messages="fieldErrors.note"
            />
          </v-card-text>
        </v-card>

        <v-card class="mb-4">
          <h2 class="step"><span>3</span>Thanh toán</h2>
          <v-card-text class="pt-2">
            <v-radio-group v-model="form.paymentMethod" hide-details class="payment" aria-label="Cách thanh toán">
              <v-radio
                v-for="(text, value) in PAYMENT_METHODS"
                :key="value"
                :value="value"
                :label="text"
                color="primary"
                :class="{ selected: form.paymentMethod === value }"
              />
            </v-radio-group>
            <p v-if="form.paymentMethod === 'BankTransfer'" class="text-caption text-medium-emphasis mt-2 mb-0">
              Số tài khoản HomeClean sẽ hiện trong đơn khi đã có nhân viên nhận. Bạn chuyển khoản sau khi xong việc.
            </p>
          </v-card-text>
        </v-card>

        <v-alert v-if="submitError" type="error" variant="tonal" class="mb-4">
          {{ submitError }}
          <template v-if="submitErrorCode === 'BOOKING_LIMIT_REACHED'" #append>
            <v-btn variant="text" :to="{ name: 'customer-bookings' }">Xem đơn của tôi</v-btn>
          </template>
        </v-alert>

        <!-- Man hinh nho: khung tong tien nam duoi form -> nhac lai tong tien ngay tren nut -->
        <v-sheet v-if="quote && !quoteError" class="d-flex d-md-none justify-space-between align-center pa-3 mb-3" color="primary-soft" rounded>
          <span class="font-weight-bold">Tổng tiền</span>
          <span class="text-h6 text-primary font-weight-bold">{{ formatMoney(quote.totalPrice) }}</span>
        </v-sheet>
        <v-btn type="submit" color="primary" variant="flat" size="large" block :loading="saving">
          Xác nhận đặt lịch
        </v-btn>
        <p class="text-caption text-medium-emphasis text-center mt-2">
          Bạn không cần chọn nhân viên: nhân viên đã được duyệt ở khu vực của bạn sẽ nhận đơn.
        </p>
      </v-form>
    </v-col>

    <!-- Tom tat + tong tien (tinh boi server) -->
    <v-col cols="12" md="5">
      <v-card class="booking-summary">
        <ServiceImage :src="service.imageUrl" :alt="service.name" :category-id="service.categoryId" height="180" />
        <v-card-item>
          <v-card-title class="text-wrap">{{ service.name }}</v-card-title>
          <v-card-subtitle>{{ priceText(service) }}</v-card-subtitle>
        </v-card-item>
        <v-divider />
        <v-card-text>
          <v-progress-linear v-if="quoting" indeterminate color="primary" class="mb-3" />

          <v-alert v-if="quoteError" type="warning" variant="tonal" density="compact">
            {{ quoteError }}
            <div v-if="quoteErrorCode === 'BOOKING_LIMIT_REACHED'" class="mt-2">
              <v-btn size="small" variant="tonal" :to="{ name: 'customer-bookings' }">Xem đơn của tôi</v-btn>
            </div>
          </v-alert>

          <template v-else-if="quote">
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Thời gian</span>
              <span class="text-right">{{ formatSchedule(quote.scheduledStart, quote.scheduledEnd) }}</span>
            </div>
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Thời lượng</span>
              <span>{{ formatMinutes(quote.durationMinutes) }}</span>
            </div>
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Số lượng</span>
              <span>{{ quantityUnitText(quote.pricingType, quote.quantity) }}</span>
            </div>
            <div class="d-flex justify-space-between mb-2">
              <span class="text-medium-emphasis">Đơn giá</span>
              <span>{{ formatMoney(quote.unitPrice) }}</span>
            </div>
            <v-divider class="my-3" />
            <div class="d-flex justify-space-between align-center">
              <span class="font-weight-bold">Tổng tiền</span>
              <span class="text-h5 text-primary font-weight-bold" data-testid="quote-total">{{ formatMoney(quote.totalPrice) }}</span>
            </div>
            <p class="text-caption text-medium-emphasis mt-3 mb-0">
              Nếu đến {{ formatDateTime(quote.expiresAt) }} chưa có nhân viên nhận, đơn sẽ tự hết hạn (bạn không mất phí).
            </p>
          </template>

          <p v-else-if="!quoting" class="text-medium-emphasis mb-0">
            Chọn ngày, giờ{{ isFixed ? '' : ' và số lượng' }} để xem tổng tiền.
          </p>
        </v-card-text>
      </v-card>
    </v-col>
  </v-row>
</template>

<style scoped>
.step {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 16px 16px 8px;
  font-size: 1rem;
  font-weight: 700;
}
.step span {
  display: grid;
  place-items: center;
  width: 26px;
  height: 26px;
  border-radius: 50%;
  font-size: 0.8125rem;
  color: rgb(var(--v-theme-primary));
  background: rgba(var(--v-theme-primary), 0.12);
}
.quantity :deep(input) {
  text-align: center;
  font-weight: 700;
  appearance: textfield;
}
.quantity :deep(input)::-webkit-inner-spin-button,
.quantity :deep(input)::-webkit-outer-spin-button {
  appearance: none;
  margin: 0;
}
.quantity :deep(.v-input__prepend),
.quantity :deep(.v-input__append) {
  padding-top: 2px;
  margin-inline: 0;
}
.quantity :deep(.v-input__prepend) {
  margin-inline-end: 8px;
}
.quantity :deep(.v-input__append) {
  margin-inline-start: 8px;
}
.quantity :deep(.v-btn) {
  border-color: rgba(var(--v-border-color), 0.4);
}
/* Hai o chon lon thay cho hai nut tron nho (van la radio nen dung duoc ban phim) */
.payment :deep(.v-selection-control-group) {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(230px, 1fr));
  gap: 12px;
}
.payment :deep(.v-radio) {
  grid-area: auto; /* Vuetify dat san grid-area: control -> hai o de len nhau */
  border: 1px solid rgba(var(--v-border-color), 0.4);
  border-radius: 8px;
  padding: 2px 8px;
}
.payment :deep(.v-radio.selected) {
  border-color: rgb(var(--v-theme-primary));
  background: rgb(var(--v-theme-primary-soft));
}
.payment :deep(.v-label) {
  width: 100%;
  opacity: 1;
  font-size: 0.875rem;
  font-weight: 500;
}
@media (min-width: 960px) {
  .booking-summary {
    position: sticky;
    top: 88px;
  }
}
</style>
