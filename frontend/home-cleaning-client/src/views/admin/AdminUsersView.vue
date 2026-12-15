<script setup>
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import DataTable from '../../components/common/DataTable.vue'
import FormDialog from '../../components/common/FormDialog.vue'
import InfoRow from '../../components/common/InfoRow.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { useNotifyStore } from '../../stores/notify'
import { getUser, listUsers, lockUser, unlockUser } from '../../services/adminUserApi'
import { getErrorMessage } from '../../utils/apiError'
import { ROLE_LABELS } from '../../utils/roles'
import { formatDateTime, workerStatus } from '../../utils/labels'

// Admin xem va khoa / mo khoa tai khoan (AD-01, D50). Khong khoa duoc tai khoan quan tri.
const notify = useNotifyStore()

const TABS = [
  { value: 'All', title: 'Tất cả' },
  { value: 'Customer', title: 'Khách hàng' },
  { value: 'Worker', title: 'Nhân viên' },
  { value: 'Admin', title: 'Quản trị viên' },
]
const ACTIVE_OPTIONS = [
  { value: 'all', title: 'Mọi tình trạng' },
  { value: 'true', title: 'Đang hoạt động' },
  { value: 'false', title: 'Đã khoá' },
]
const headers = [
  { title: 'Người dùng', key: 'fullName' },
  { title: 'Số điện thoại', key: 'phone' },
  { title: 'Vai trò', key: 'role' },
  { title: 'Tài khoản', key: 'isActive' },
  { title: 'Ngày tạo', key: 'createdAt' },
  { title: '', key: 'actions', align: 'end' },
]

// ----- Danh sach -----
const tab = ref('All')
const active = ref('all')
const search = ref('')
const page = ref(1)
const pageSize = ref(20)
const items = ref([])
const total = ref(0)
const loading = ref(false)
const listError = ref('')

async function load() {
  loading.value = true
  listError.value = ''
  try {
    const result = await listUsers({
      page: page.value,
      pageSize: pageSize.value,
      role: tab.value === 'All' ? null : tab.value,
      isActive: active.value === 'all' ? null : active.value,
      q: search.value,
    })
    items.value = result.items
    total.value = result.total
  } catch (e) {
    listError.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

// Doi bo loc -> ve trang 1. Neu da o trang 1 thi tu tai lai (bang khong phat "load").
function reloadFromFirstPage() {
  if (page.value !== 1) page.value = 1
  else load()
}

watch([tab, active], reloadFromFirstPage)

let searchTimer
watch(search, () => {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(reloadFromFirstPage, 400)
})
onBeforeUnmount(() => clearTimeout(searchTimer))

// ----- Chi tiet -----
const detailOpen = ref(false)
const detail = ref(null)
const detailLoading = ref(false)
const detailError = ref('')

async function openDetail(id) {
  detailOpen.value = true
  detail.value = null
  detailError.value = ''
  detailLoading.value = true
  try {
    detail.value = await getUser(id)
  } catch (e) {
    detailError.value = getErrorMessage(e)
  } finally {
    detailLoading.value = false
  }
}

// Link sang danh sach don da loc theo nguoi nay (khach: don da dat; nhan vien: viec da nhan)
const bookingsLink = computed(() => {
  const d = detail.value
  if (!d || d.role === 'Admin') return null
  const key = d.role === 'Worker' ? 'workerId' : 'customerId'
  return { name: 'admin-bookings', query: { [key]: d.id, name: d.fullName } }
})

// ----- Khoa / mo khoa (co hoi lai truoc khi lam) -----
const confirmOpen = ref(false)
const confirmSaving = ref(false)
const confirmError = ref('')
const willLock = computed(() => detail.value?.isActive === true)

function openConfirm() {
  confirmError.value = ''
  confirmOpen.value = true
}

async function submitConfirm() {
  confirmSaving.value = true
  confirmError.value = ''
  try {
    const locking = willLock.value
    detail.value = await (locking ? lockUser : unlockUser)(detail.value.id)
    notify.success(locking ? 'Đã khoá tài khoản.' : 'Đã mở khoá tài khoản.')
    confirmOpen.value = false
    load()
  } catch (e) {
    confirmError.value = getErrorMessage(e)
  } finally {
    confirmSaving.value = false
  }
}
</script>

<template>
  <h1 class="text-h5">Người dùng</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">Xem tài khoản khách hàng, nhân viên và quản trị viên; khoá hoặc mở khoá khi cần.</p>

  <StatusTabs v-model="tab" :items="TABS" class="mb-4" />

  <v-card>
    <v-card-text>
      <div class="filters">
        <v-text-field
          v-model="search"
          prepend-inner-icon="mdi-magnify"
          label="Tìm tên, email, SĐT"
          density="compact"
          clearable
          hide-details
          max-width="420"
          min-width="240"
        />
        <v-select
          v-model="active"
          :items="ACTIVE_OPTIONS"
          label="Tình trạng"
          density="compact"
          hide-details
          max-width="200"
          min-width="180"
        />
      </div>
      <v-alert v-if="listError" type="error" variant="tonal" density="compact" class="mb-4">{{ listError }}</v-alert>

      <DataTable
        v-model:page="page"
        v-model:page-size="pageSize"
        :headers="headers"
        :items="items"
        :total="total"
        :loading="loading"
        no-data-text="Không có người dùng nào"
        @load="load"
      >
        <template #[`item.fullName`]="{ item }">
          <div class="font-weight-medium">{{ item.fullName }}</div>
          <div class="text-caption text-medium-emphasis">{{ item.email }}</div>
        </template>
        <template #[`item.role`]="{ item }">
          {{ ROLE_LABELS[item.role] ?? item.role }}
          <v-chip
            v-if="item.approvalStatus"
            :color="workerStatus(item.approvalStatus).color"
            variant="tonal"
            size="x-small"
            class="ml-1"
          >
            {{ workerStatus(item.approvalStatus).text }}
          </v-chip>
        </template>
        <template #[`item.isActive`]="{ item }">
          <v-chip :color="item.isActive ? 'success' : 'error'" variant="tonal" size="small">
            {{ item.isActive ? 'Hoạt động' : 'Đã khoá' }}
          </v-chip>
        </template>
        <template #[`item.createdAt`]="{ item }">{{ formatDateTime(item.createdAt) }}</template>
        <template #[`item.actions`]="{ item }">
          <v-btn size="small" variant="tonal" color="primary" @click="openDetail(item.id)">Xem</v-btn>
        </template>
      </DataTable>
    </v-card-text>
  </v-card>

  <!-- Chi tiet nguoi dung -->
  <v-dialog v-model="detailOpen" max-width="640" scrollable>
    <v-card>
      <v-card-title class="d-flex align-center flex-wrap ga-2">
        Thông tin tài khoản
        <v-spacer />
        <v-chip v-if="detail" :color="detail.isActive ? 'success' : 'error'" variant="tonal" size="small">
          {{ detail.isActive ? 'Hoạt động' : 'Đã khoá' }}
        </v-chip>
      </v-card-title>
      <v-divider />
      <v-card-text>
        <v-progress-linear v-if="detailLoading" indeterminate color="primary" />
        <v-alert v-if="detailError && !confirmOpen" type="error" variant="tonal" density="compact" class="mb-4">{{ detailError }}</v-alert>

        <template v-if="detail">
          <InfoRow icon="mdi-account-outline" label="Họ tên">{{ detail.fullName }}</InfoRow>
          <InfoRow icon="mdi-badge-account-outline" label="Vai trò">{{ ROLE_LABELS[detail.role] ?? detail.role }}</InfoRow>
          <InfoRow icon="mdi-email-outline" label="Email">{{ detail.email }}</InfoRow>
          <InfoRow icon="mdi-phone-outline" label="Số điện thoại">{{ detail.phone }}</InfoRow>
          <InfoRow v-if="detail.address" icon="mdi-map-marker-outline" label="Địa chỉ">{{ detail.address }}</InfoRow>
          <InfoRow icon="mdi-calendar-plus" label="Tạo lúc">{{ formatDateTime(detail.createdAt) }}</InfoRow>
          <InfoRow icon="mdi-calendar-edit" label="Cập nhật">{{ formatDateTime(detail.updatedAt) }}</InfoRow>
          <InfoRow v-if="detail.role === 'Customer'" icon="mdi-clipboard-text-outline" label="Đơn đặt lịch">{{ detail.bookingCount }} đơn, {{ detail.activeBookingCount }} đang chạy</InfoRow>
          <template v-if="detail.worker">
            <InfoRow icon="mdi-shield-check-outline" label="Hồ sơ">
              <v-chip :color="workerStatus(detail.worker.approvalStatus).color" variant="tonal" size="x-small">
                {{ workerStatus(detail.worker.approvalStatus).text }}
              </v-chip>
            </InfoRow>
            <InfoRow icon="mdi-star-outline" label="Điểm">
              {{ detail.worker.reviewCount ? `${detail.worker.avgRating.toFixed(1)} ★ (${detail.worker.reviewCount} đánh giá)` : 'Chưa có đánh giá' }}
            </InfoRow>
            <InfoRow icon="mdi-briefcase-outline" label="Công việc">
              {{ detail.worker.completedCount }} hoàn thành, {{ detail.worker.activeJobCount }} đang nhận, {{ detail.worker.cancelledByWorkerCount }} lần bỏ nhận
            </InfoRow>
          </template>

          <v-alert v-if="detail.role === 'Admin'" type="info" variant="tonal" density="compact" class="mt-4">
            Không thể khoá tài khoản quản trị viên.
          </v-alert>
        </template>
      </v-card-text>
      <v-divider />
      <v-card-actions>
        <template v-if="detail && detail.role !== 'Admin'">
          <v-btn v-if="detail.isActive" color="error" variant="tonal" prepend-icon="mdi-lock-outline" @click="openConfirm">
            Khoá tài khoản
          </v-btn>
          <v-btn v-else color="success" variant="flat" prepend-icon="mdi-lock-open-variant-outline" @click="openConfirm">
            Mở khoá
          </v-btn>
          <v-btn v-if="bookingsLink" variant="text" color="primary" :to="bookingsLink">Xem đơn</v-btn>
        </template>
        <v-spacer />
        <v-btn variant="text" @click="detailOpen = false">Đóng</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>

  <!-- Hoi lai truoc khi khoa / mo khoa -->
  <FormDialog
    v-if="detail"
    v-model="confirmOpen"
    :title="(willLock ? 'Khoá tài khoản ' : 'Mở khoá tài khoản ') + detail.fullName + '?'"
    :submit-text="willLock ? 'Khoá' : 'Mở khoá'"
    :submit-color="willLock ? 'error' : 'success'"
    cancel-text="Đóng"
    :loading="confirmSaving"
    :error="confirmError"
    @submit="submitConfirm"
  >
    <template v-if="willLock">
      <p>Người này sẽ bị đăng xuất ngay và không đăng nhập lại được cho đến khi được mở khoá.</p>
      <p class="mt-2 text-medium-emphasis">
        Các đơn hiện có không tự thay đổi.
        <template v-if="detail.worker?.activeJobCount">
          Nhân viên này đang nhận {{ detail.worker.activeJobCount }} việc — hãy xem và huỷ đơn nếu cần.
        </template>
        <template v-else-if="detail.activeBookingCount">
          Khách này có {{ detail.activeBookingCount }} đơn đang chạy — hãy xem và huỷ đơn nếu cần.
        </template>
      </p>
    </template>
    <p v-else>Người này sẽ đăng nhập và dùng hệ thống lại được như bình thường.</p>
  </FormDialog>
</template>
