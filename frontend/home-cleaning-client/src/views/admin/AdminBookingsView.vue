<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useDisplay } from 'vuetify'
import BookingCard from '../../components/common/BookingCard.vue'
import DataTable from '../../components/common/DataTable.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { listAdminBookings } from '../../services/adminBookingApi'
import { getDistricts } from '../../services/catalogApi'
import { getErrorMessage } from '../../utils/apiError'
import { BOOKING_STATUS, bookingStatus, formatDateTime, formatMoney } from '../../utils/labels'

// Admin xem moi don (BK-09, D51). Loc theo ?customerId= / ?workerId= khi di tu trang "Người dùng".
const route = useRoute()
const router = useRouter()
const { smAndDown } = useDisplay() // dien thoai: dung the don gon thay cho dong bang 8 cot

const TABS = [{ value: 'All', title: 'Tất cả' }, ...Object.entries(BOOKING_STATUS).map(([value, s]) => ({ value, title: s.text }))]
const headers = [
  { title: 'Mã đơn', key: 'bookingCode' },
  { title: 'Dịch vụ', key: 'serviceName', minWidth: 125 },
  { title: 'Giờ hẹn', key: 'scheduledStart', minWidth: 100 },
  { title: 'Khách', key: 'customerName', minWidth: 90 },
  { title: 'Nhân viên', key: 'workerName', minWidth: 90 },
  { title: 'Tổng tiền', key: 'totalPrice', align: 'end' },
  { title: 'Trạng thái', key: 'status' },
  { title: '', key: 'actions', align: 'end' },
]

// Loc theo nguoi (tu query tren URL)
const personFilter = computed(() => {
  const name = route.query.name || ''
  if (route.query.customerId) return { key: 'customerId', id: Number(route.query.customerId), text: `Khách: ${name || '#' + route.query.customerId}` }
  if (route.query.workerId) return { key: 'workerId', id: Number(route.query.workerId), text: `Nhân viên: ${name || '#' + route.query.workerId}` }
  return null
})
function clearPersonFilter() {
  router.replace({ name: 'admin-bookings', query: route.query.status ? { status: route.query.status } : {} })
}

// ----- Danh sach -----
// Tab luu tren URL (?status=) de mo thang tu trang tong quan va F5 khong mat
const validTab = (v) => (TABS.some((t) => t.value === v) ? v : 'All')
const tab = ref(validTab(route.query.status))
const districtId = ref(null)
const districts = ref([])
const search = ref('')
const page = ref(1)
const pageSize = ref(20)
const items = ref([])
const total = ref(0)
const loading = ref(false)
const listError = ref('')

onMounted(async () => {
  try {
    districts.value = await getDistricts()
  } catch {
    // khong co danh sach quan thi bo qua bo loc nay
  }
})

async function load() {
  loading.value = true
  listError.value = ''
  try {
    const result = await listAdminBookings({
      page: page.value,
      pageSize: pageSize.value,
      status: tab.value === 'All' ? null : tab.value,
      districtId: districtId.value,
      q: search.value,
      ...(personFilter.value ? { [personFilter.value.key]: personFilter.value.id } : {}),
    })
    items.value = result.items
    total.value = result.total
  } catch (e) {
    listError.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

function reloadFromFirstPage() {
  if (page.value !== 1) page.value = 1
  else load()
}

watch([tab, districtId, () => `${personFilter.value?.key}:${personFilter.value?.id}`], reloadFromFirstPage)
watch(tab, (value) => {
  router.replace({ query: { ...route.query, status: value === 'All' ? undefined : value } })
})
watch(() => route.query.status, (value) => {
  if (route.name === 'admin-bookings') tab.value = validTab(value)
})

let searchTimer
watch(search, () => {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(reloadFromFirstPage, 400)
})
onBeforeUnmount(() => clearTimeout(searchTimer))

function openBooking(id) {
  router.push({ name: 'admin-booking-detail', params: { id } })
}
</script>

<template>
  <h1 class="text-h5">Đơn đặt lịch</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">Xem mọi đơn trong hệ thống. Mở từng đơn để xem chi tiết hoặc huỷ kèm lý do.</p>

  <StatusTabs v-model="tab" :items="TABS" class="mb-4" />

  <v-card>
    <v-card-text>
      <div class="filters">
        <v-text-field
          v-model="search"
          prepend-inner-icon="mdi-magnify"
          label="Tìm mã đơn, tên khách, SĐT"
          density="compact"
          clearable
          hide-details
          max-width="420"
          min-width="240"
        />
        <v-select
          v-model="districtId"
          :items="districts"
          item-title="name"
          item-value="id"
          label="Quận / huyện"
          density="compact"
          clearable
          hide-details
          max-width="220"
          min-width="180"
        />
        <v-chip
          v-if="personFilter"
          color="primary"
          variant="tonal"
          closable
          prepend-icon="mdi-account-filter-outline"
          data-testid="person-filter"
          @click:close="clearPersonFilter"
        >
          {{ personFilter.text }}
        </v-chip>
      </div>
      <v-alert v-if="listError" type="error" variant="tonal" density="compact" class="mb-4">{{ listError }}</v-alert>

      <DataTable
        v-model:page="page"
        v-model:page-size="pageSize"
        :headers="headers"
        :items="items"
        :total="total"
        :loading="loading"
        no-data-text="Không có đơn nào"
        @load="load"
      >
        <template v-if="smAndDown" #item="{ item }">
          <tr class="card-row"><td :colspan="headers.length"><BookingCard :booking="item" viewer="Admin" /></td></tr>
        </template>
        <template #[`item.bookingCode`]="{ item }">
          <span class="font-weight-medium text-no-wrap">{{ item.bookingCode }}</span>
          <div class="text-caption text-medium-emphasis">{{ item.districtName }}</div>
        </template>
        <template #[`item.scheduledStart`]="{ item }">{{ formatDateTime(item.scheduledStart) }}</template>
        <template #[`item.workerName`]="{ item }">
          <span v-if="item.workerName">{{ item.workerName }}</span>
          <span v-else class="text-medium-emphasis">—</span>
        </template>
        <template #[`item.totalPrice`]="{ item }">{{ formatMoney(item.totalPrice) }}</template>
        <template #[`item.status`]="{ item }">
          <v-chip :color="bookingStatus(item.status).color" variant="tonal" size="small">
            {{ bookingStatus(item.status).text }}
          </v-chip>
        </template>
        <template #[`item.actions`]="{ item }">
          <v-btn size="small" variant="tonal" color="primary" @click="openBooking(item.id)">Xem</v-btn>
        </template>
      </DataTable>
    </v-card-text>
  </v-card>
</template>
