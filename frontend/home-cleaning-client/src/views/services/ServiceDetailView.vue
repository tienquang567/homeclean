<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import ServiceImage from '../../components/common/ServiceImage.vue'
import { useAuthStore } from '../../stores/auth'
import { getService } from '../../services/catalogApi'
import { getErrorCode, getErrorMessage } from '../../utils/apiError'
import { pageTitle } from '../../utils/brand'
import { PRICING_TYPES, formatMoney, priceText, publicDurationText, quantityText } from '../../utils/labels'

// Chi tiet dich vu cong khai (SV-06). Dich vu/danh muc dang tat -> API tra 404.
const route = useRoute()
const auth = useAuthStore()

const service = ref(null)
const loading = ref(true)
const notFound = ref(false)
const error = ref('')

async function load() {
  loading.value = true
  notFound.value = false
  error.value = ''
  service.value = null
  try {
    service.value = await getService(route.params.id)
    document.title = pageTitle(`${service.value.name}`)
  } catch (e) {
    if (getErrorCode(e) === 'NOT_FOUND') notFound.value = true
    else error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}
watch(() => route.params.id, (id) => { if (id) load() }, { immediate: true })

// Cach tinh tien de khach hieu truoc khi dat (D01): tong = don gia x so luong
const priceExplain = computed(() => {
  const s = service.value
  if (!s) return ''
  if (s.pricingType === 'Fixed') return `Trọn gói ${formatMoney(s.price)} cho một lần làm.`
  const unit = PRICING_TYPES[s.pricingType].unit
  const example = s.minQuantity ?? 1
  return `Tổng tiền = ${formatMoney(s.price)} × số ${unit}. Ví dụ ${example} ${unit} = ${formatMoney(s.price * example)}.`
})

const isCustomer = computed(() => auth.role === 'Customer')
const bookPath = computed(() => `/customer/book/${route.params.id}`)
</script>

<template>
  <v-container class="py-8" style="max-width: 1200px">
    <v-btn variant="text" prepend-icon="mdi-arrow-left" class="mb-4 px-0" :to="{ name: 'services' }">Tất cả dịch vụ</v-btn>

    <v-progress-linear v-if="loading" indeterminate color="primary" />

    <v-sheet v-else-if="notFound" class="text-center py-12" color="grey-lighten-4" rounded>
      <v-icon icon="mdi-broom" size="48" color="grey" />
      <p class="mt-3 mb-4">Dịch vụ không tồn tại hoặc đã ngừng cung cấp.</p>
      <v-btn color="primary" variant="tonal" :to="{ name: 'services' }">Xem dịch vụ khác</v-btn>
    </v-sheet>

    <v-alert v-else-if="error" type="error" variant="tonal">
      {{ error }}
      <template #append><v-btn variant="text" @click="load">Thử lại</v-btn></template>
    </v-alert>

    <div v-else-if="service" class="detail">
      <div class="detail-image">
        <ServiceImage :src="service.imageUrl" :alt="service.name" :category-id="service.categoryId" height="400" rounded="lg" />
      </div>
      <div class="detail-info">
        <v-card class="pa-5 pa-sm-6">
        <v-chip size="small" variant="tonal" color="primary" class="mb-2" :to="{ name: 'services', query: { categoryId: service.categoryId } }">
          {{ service.categoryName }}
        </v-chip>
        <h1 class="text-h4 mb-3">{{ service.name }}</h1>
        <div class="text-h5 text-primary mb-1">{{ priceText(service) }}</div>
        <div class="text-body-2 text-medium-emphasis mb-4">{{ priceExplain }}</div>

        <v-list density="compact" class="bg-transparent mb-4">
          <v-list-item prepend-icon="mdi-cash" title="Cách tính giá" :subtitle="PRICING_TYPES[service.pricingType]?.text" />
          <v-list-item prepend-icon="mdi-clock-outline" title="Thời lượng" :subtitle="publicDurationText(service)" />
          <v-list-item v-if="quantityText(service)" prepend-icon="mdi-counter" title="Số lượng" :subtitle="quantityText(service)" />
          <v-list-item prepend-icon="mdi-map-marker-outline" title="Khu vực" subtitle="Các quận nội thành Hà Nội" />
        </v-list>

        <!-- Khach chi dat lich, khong chon nhan vien (D40). Chua dang nhap -> dang nhap xong vao thang trang dat lich. -->
        <template v-if="!auth.isAuthenticated">
          <v-btn color="primary" size="large" block :to="{ name: 'login', query: { redirect: bookPath } }">
            Đăng nhập để đặt lịch
          </v-btn>
        </template>
        <template v-else-if="isCustomer">
          <v-btn color="primary" size="large" block prepend-icon="mdi-calendar-check" :to="bookPath">Đặt lịch</v-btn>
          <p class="text-caption text-medium-emphasis mt-2 text-center">
            Nhân viên đã được duyệt ở khu vực của bạn sẽ nhận đơn.
          </p>
        </template>
        <p v-else class="text-caption text-medium-emphasis">Chỉ tài khoản khách hàng mới đặt lịch được.</p>
        </v-card>
      </div>

      <div class="detail-text">
        <h2 class="text-h6 mb-2">Mô tả dịch vụ</h2>
        <p style="white-space: pre-line">{{ service.description }}</p>
      </div>
    </div>
  </v-container>
</template>

<style scoped>
/* Dien thoai: anh -> gia + nut dat -> mo ta. May tinh: khung gia nam cot phai. */
.detail {
  display: grid;
  gap: 24px;
}
@media (min-width: 960px) {
  .detail {
    grid-template-columns: 7fr 5fr;
    grid-template-rows: auto 1fr;
    grid-template-areas: 'image info' 'text info';
    align-items: start;
  }
  .detail-image { grid-area: image; }
  .detail-info { grid-area: info; }
  .detail-text { grid-area: text; }
}
</style>
