<script setup>
import { ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from '../../components/common/DataTable.vue'
import { listMyBookings } from '../../services/bookingApi'
import { getErrorMessage } from '../../utils/apiError'
import { bookingStatus, formatMoney, formatSchedule, quantityUnitText } from '../../utils/labels'

// Don cua toi (BK-02, D41): loc theo trang thai, moi nhat truoc. Tab luu tren URL (?status=) de F5 khong mat.
const route = useRoute()
const router = useRouter()

const TABS = [
  { value: 'All', title: 'Tất cả' },
  { value: 'Pending', title: 'Đang tìm nhân viên' },
  { value: 'Confirmed', title: 'Đã có nhân viên' },
  { value: 'InProgress', title: 'Đang làm' },
  { value: 'Completed', title: 'Hoàn thành' },
  { value: 'Cancelled', title: 'Đã huỷ' },
  { value: 'Expired', title: 'Hết hạn' },
]
const headers = [
  { title: 'Mã đơn', key: 'bookingCode' },
  { title: 'Dịch vụ', key: 'serviceName' },
  { title: 'Thời gian', key: 'scheduledStart' },
  { title: 'Khu vực', key: 'districtName' },
  { title: 'Tổng tiền', key: 'totalPrice', align: 'end' },
  { title: 'Trạng thái', key: 'status' },
  { title: '', key: 'actions', align: 'end' },
]

const validTab = (v) => (TABS.some((t) => t.value === v) ? v : 'All')
const tab = ref(validTab(route.query.status))
const page = ref(1)
const pageSize = ref(10)
const items = ref([])
const total = ref(0)
const loading = ref(false)
const error = ref('')

async function load() {
  loading.value = true
  error.value = ''
  try {
    const result = await listMyBookings({
      page: page.value,
      pageSize: pageSize.value,
      status: tab.value === 'All' ? null : tab.value,
    })
    items.value = result.items
    total.value = result.total
  } catch (e) {
    error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

watch(tab, (value) => {
  router.replace({ query: value === 'All' ? {} : { status: value } })
  if (page.value !== 1) page.value = 1
  else load()
})

function openDetail(id) {
  router.push({ name: 'customer-booking-detail', params: { id } })
}
</script>

<template>
  <div class="d-flex align-center flex-wrap ga-2 mb-4">
    <h1 class="text-h5">Đơn của tôi</h1>
    <v-spacer />
    <v-btn color="primary" prepend-icon="mdi-plus" :to="{ name: 'services' }">Đặt dịch vụ mới</v-btn>
  </div>

  <v-card>
    <v-tabs v-model="tab" color="primary" show-arrows>
      <v-tab v-for="t in TABS" :key="t.value" :value="t.value">{{ t.title }}</v-tab>
    </v-tabs>
    <v-divider />

    <v-card-text>
      <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">
        {{ error }}
        <template #append><v-btn variant="text" size="small" @click="load">Thử lại</v-btn></template>
      </v-alert>

      <DataTable
        v-model:page="page"
        v-model:page-size="pageSize"
        :headers="headers"
        :items="items"
        :total="total"
        :loading="loading"
        no-data-text="Chưa có đơn nào"
        @load="load"
      >
        <template #[`item.bookingCode`]="{ item }">
          <span class="font-weight-medium text-no-wrap">{{ item.bookingCode }}</span>
        </template>
        <template #[`item.serviceName`]="{ item }">
          <div>{{ item.serviceName }}</div>
          <div class="text-caption text-medium-emphasis">{{ quantityUnitText(item.pricingType, item.quantity) }}</div>
        </template>
        <template #[`item.scheduledStart`]="{ item }">{{ formatSchedule(item.scheduledStart, item.scheduledEnd) }}</template>
        <template #[`item.totalPrice`]="{ item }"><span class="text-no-wrap">{{ formatMoney(item.totalPrice) }}</span></template>
        <template #[`item.status`]="{ item }">
          <v-chip :color="bookingStatus(item.status).color" variant="tonal" size="small">
            {{ bookingStatus(item.status).text }}
          </v-chip>
          <div v-if="item.workerName" class="text-caption text-medium-emphasis mt-1">{{ item.workerName }}</div>
        </template>
        <template #[`item.actions`]="{ item }">
          <v-btn size="small" variant="tonal" color="primary" @click="openDetail(item.id)">Xem</v-btn>
        </template>
      </DataTable>
    </v-card-text>
  </v-card>
</template>
