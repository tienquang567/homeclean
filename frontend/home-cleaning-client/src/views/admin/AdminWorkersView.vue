<script setup>
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import DataTable from '../../components/common/DataTable.vue'
import FormDialog from '../../components/common/FormDialog.vue'
import InfoRow from '../../components/common/InfoRow.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { useNotifyStore } from '../../stores/notify'
import {
  approveWorker, getWorker, listWorkers, reactivateWorker, rejectWorker, suspendWorker,
} from '../../services/adminWorkerApi'
import { getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { rules } from '../../utils/validators'
import { formatDateTime, workerStatus } from '../../utils/labels'

// Admin xem va duyet nhan vien (WK-02, D35). Mac dinh mo tab "Cho duyet".
const notify = useNotifyStore()

const TABS = [
  { value: 'Pending', title: 'Chờ duyệt' },
  { value: 'Approved', title: 'Đã duyệt' },
  { value: 'Rejected', title: 'Bị từ chối' },
  { value: 'Suspended', title: 'Tạm ngưng' },
  { value: 'All', title: 'Tất cả' },
]
const headers = [
  { title: 'Nhân viên', key: 'fullName' },
  { title: 'Số điện thoại', key: 'phone' },
  { title: 'Khu vực', key: 'districtNames' },
  { title: 'Kinh nghiệm', key: 'experienceYears', align: 'center' },
  { title: 'Trạng thái', key: 'approvalStatus' },
  { title: 'Ngày đăng ký', key: 'createdAt' },
  { title: '', key: 'actions', align: 'end' },
]

// ----- Danh sach -----
const tab = ref('Pending')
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
    const result = await listWorkers({
      page: page.value,
      pageSize: pageSize.value,
      status: tab.value === 'All' ? null : tab.value,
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

watch(tab, reloadFromFirstPage)

let searchTimer
watch(search, () => {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(reloadFromFirstPage, 400)
})
onBeforeUnmount(() => clearTimeout(searchTimer))

// ----- Chi tiet + thao tac -----
const detailOpen = ref(false)
const detail = ref(null)
const detailLoading = ref(false)
const detailError = ref('')
const acting = ref(false)

const detailStatus = computed(() => workerStatus(detail.value?.approvalStatus))

async function openDetail(id) {
  detailOpen.value = true
  detail.value = null
  detailError.value = ''
  detailLoading.value = true
  try {
    detail.value = await getWorker(id)
  } catch (e) {
    detailError.value = getErrorMessage(e)
  } finally {
    detailLoading.value = false
  }
}

// Chay thao tac, cap nhat chi tiet + danh sach. Loi trang thai (409) -> tai lai chi tiet de thay trang thai moi.
async function runAction(action, successMessage) {
  acting.value = true
  detailError.value = ''
  try {
    detail.value = await action()
    notify.success(successMessage)
    load()
    return true
  } catch (e) {
    detailError.value = getErrorMessage(e)
    if (e?.response?.status === 409 && detail.value) {
      getWorker(detail.value.userId).then((d) => { detail.value = d }).catch(() => {})
      load()
    }
    return false
  } finally {
    acting.value = false
  }
}

const approve = () => runAction(() => approveWorker(detail.value.userId), 'Đã duyệt nhân viên.')
const reactivate = () => runAction(() => reactivateWorker(detail.value.userId), 'Đã mở lại tài khoản nhân viên.')

// ----- Hop thoai nhap ly do (tu choi / tam ngung) -----
const REASON_ACTIONS = {
  reject: { title: 'Từ chối hồ sơ', submitText: 'Từ chối', color: 'error', call: rejectWorker, done: 'Đã từ chối hồ sơ.' },
  suspend: { title: 'Tạm ngưng nhân viên', submitText: 'Tạm ngưng', color: 'warning', call: suspendWorker, done: 'Đã tạm ngưng nhân viên.' },
}
const reasonOpen = ref(false)
const reasonKind = ref('reject')
const reason = ref('')
const reasonSaving = ref(false)
const reasonError = ref('')
const reasonFieldErrors = ref({})
const reasonAction = computed(() => REASON_ACTIONS[reasonKind.value])

function openReason(kind) {
  reasonKind.value = kind
  reason.value = ''
  reasonError.value = ''
  reasonFieldErrors.value = {}
  reasonOpen.value = true
}

async function submitReason() {
  reasonSaving.value = true
  reasonError.value = ''
  reasonFieldErrors.value = {}
  try {
    const { call, done } = reasonAction.value
    detail.value = await call(detail.value.userId, reason.value.trim())
    notify.success(done)
    reasonOpen.value = false
    load()
  } catch (e) {
    reasonError.value = getErrorMessage(e)
    reasonFieldErrors.value = getFieldErrors(e)
  } finally {
    reasonSaving.value = false
  }
}
</script>

<template>
  <h1 class="text-h5">Nhân viên</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">Duyệt hồ sơ trước khi nhân viên được nhận việc; tạm ngưng khi có vấn đề.</p>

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
        item-value="userId"
        no-data-text="Không có nhân viên nào"
        @load="load"
      >
        <template #[`item.fullName`]="{ item }">
          <div class="font-weight-medium">{{ item.fullName }}</div>
          <div class="text-caption text-medium-emphasis">{{ item.email }}</div>
        </template>
        <template #[`item.districtNames`]="{ item }">
          <span v-if="item.districtNames.length">{{ item.districtNames.join(', ') }}</span>
          <span v-else class="text-medium-emphasis">Chưa chọn</span>
        </template>
        <template #[`item.experienceYears`]="{ item }">{{ item.experienceYears }} năm</template>
        <template #[`item.approvalStatus`]="{ item }">
          <v-chip :color="workerStatus(item.approvalStatus).color" variant="tonal" size="small">
            {{ workerStatus(item.approvalStatus).text }}
          </v-chip>
          <v-chip v-if="!item.isProfileComplete" color="grey" variant="outlined" size="x-small" class="ml-1">
            Hồ sơ thiếu
          </v-chip>
        </template>
        <template #[`item.createdAt`]="{ item }">{{ formatDateTime(item.createdAt) }}</template>
        <template #[`item.actions`]="{ item }">
          <v-btn size="small" variant="tonal" color="primary" @click="openDetail(item.userId)">Xem</v-btn>
        </template>
      </DataTable>
    </v-card-text>
  </v-card>

  <!-- Chi tiet nhan vien -->
  <v-dialog v-model="detailOpen" max-width="680" scrollable>
    <v-card>
      <v-card-title class="d-flex align-center">
        Hồ sơ nhân viên
        <v-spacer />
        <v-chip v-if="detail" :color="detailStatus.color" variant="tonal" size="small">{{ detailStatus.text }}</v-chip>
      </v-card-title>
      <v-divider />
      <v-card-text>
        <v-progress-linear v-if="detailLoading" indeterminate color="primary" />
        <v-alert v-if="detailError" type="error" variant="tonal" density="compact" class="mb-4">{{ detailError }}</v-alert>

        <template v-if="detail">
          <InfoRow icon="mdi-account-outline" label="Họ tên">{{ detail.fullName }}</InfoRow>
          <InfoRow icon="mdi-email-outline" label="Email">{{ detail.email }}</InfoRow>
          <InfoRow icon="mdi-phone-outline" label="Số điện thoại">{{ detail.phone }}</InfoRow>
          <InfoRow icon="mdi-map-marker-outline" label="Khu vực">{{ detail.districts.length ? detail.districts.map((d) => d.name).join(', ') : 'Chưa chọn khu vực' }}</InfoRow>
          <InfoRow icon="mdi-text-account" label="Giới thiệu">{{ detail.introduction || 'Chưa viết giới thiệu' }}</InfoRow>
          <InfoRow icon="mdi-briefcase-outline" label="Kinh nghiệm">{{ detail.experienceYears }} năm, {{ detail.completedCount }} việc đã hoàn thành</InfoRow>
          <InfoRow icon="mdi-calendar-plus" label="Đăng ký lúc">{{ formatDateTime(detail.createdAt) }}</InfoRow>
          <InfoRow v-if="detail.approvedAt" icon="mdi-calendar-check" label="Duyệt lúc">{{ formatDateTime(detail.approvedAt) }}</InfoRow>
          <InfoRow icon="mdi-lock-outline" label="Tài khoản">{{ detail.isActive ? 'Đang hoạt động' : 'Đã khoá' }}</InfoRow>

          <v-alert v-if="detail.adminNote" type="warning" variant="tonal" density="compact" class="mt-4" title="Lý do lần trước">
            {{ detail.adminNote }}
          </v-alert>
          <v-alert
            v-if="detail.approvalStatus === 'Pending' && !detail.isProfileComplete"
            type="info"
            variant="tonal"
            density="compact"
            class="mt-4"
          >
            Hồ sơ chưa đủ (cần giới thiệu và ít nhất một khu vực) nên chưa duyệt được.
          </v-alert>
        </template>
      </v-card-text>
      <v-divider />
      <v-card-actions>
        <template v-if="detail">
          <template v-if="detail.approvalStatus === 'Pending'">
            <v-btn color="success" variant="flat" :loading="acting" :disabled="!detail.isProfileComplete" @click="approve">Duyệt</v-btn>
            <v-btn color="error" variant="tonal" :disabled="acting" @click="openReason('reject')">Từ chối</v-btn>
          </template>
          <v-btn v-if="detail.approvalStatus === 'Approved'" color="warning" variant="tonal" :disabled="acting" @click="openReason('suspend')">
            Tạm ngưng
          </v-btn>
          <v-btn v-if="detail.approvalStatus === 'Suspended'" color="success" variant="flat" :loading="acting" @click="reactivate">
            Mở lại
          </v-btn>
        </template>
        <v-spacer />
        <v-btn variant="text" @click="detailOpen = false">Đóng</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>

  <!-- Nhap ly do tu choi / tam ngung -->
  <FormDialog
    v-model="reasonOpen"
    :title="reasonAction.title + (detail ? ` — ${detail.fullName}` : '')"
    :submit-text="reasonAction.submitText"
    :submit-color="reasonAction.color"
    :loading="reasonSaving"
    :error="reasonError"
    @submit="submitReason"
  >
    <v-textarea
      v-model="reason"
      label="Lý do (nhân viên sẽ thấy)"
      rows="3"
      auto-grow
      counter="1000"
      autofocus
      :rules="[rules.required('Vui lòng nhập lý do'), rules.minLength(5), rules.maxLength(1000)]"
      :error-messages="reasonFieldErrors.reason"
    />
  </FormDialog>
</template>
