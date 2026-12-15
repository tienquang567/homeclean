<script setup>
import { computed, ref } from 'vue'
import DataTable from '../../components/common/DataTable.vue'
import FormDialog from '../../components/common/FormDialog.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { useNotifyStore } from '../../stores/notify'
import { confirmTransfer, listAdminBookings } from '../../services/adminBookingApi'
import {
  approveWalletRequest, getAdminWallet, listWalletRequests, listWalletTransactions, listWorkerWallets, rejectWalletRequest,
} from '../../services/walletApi'
import { getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { rules } from '../../utils/validators'
import {
  WALLET_REQUEST_STATUS, WALLET_REQUEST_TYPES, WALLET_TX_TYPES, formatDateTime, formatMoney, formatPercent, formatSignedMoney,
} from '../../utils/labels'

// Admin (D56): hoa hong thu duoc, duyet nap/rut, xac nhan khach da chuyen khoan, so du tung nhan vien.
const notify = useNotifyStore()

const summary = ref(null)
const loadSummary = () => getAdminWallet().then((s) => { summary.value = s }).catch((e) => notify.error(getErrorMessage(e)))
loadSummary()

const tiles = computed(() => {
  const s = summary.value
  return [
    { label: `Hoa hồng đã tính (${s ? formatPercent(s.commissionRate) : '5%'})`, value: s && formatMoney(s.totalCommission), hint: s && `Từ ${s.settledBookings} đơn, tổng ${formatMoney(s.totalGross)}` },
    { label: 'Hoa hồng tháng này', value: s && formatMoney(s.monthCommission), hint: 'Tính từ ngày 1' },
    { label: 'Đang giữ của nhân viên', value: s && formatMoney(s.owedToWorkers), hint: 'Tổng các ví đang dương' },
    { label: 'Nhân viên đang nợ', value: s && formatMoney(s.owedByWorkers), hint: 'Tổng các ví đang âm' },
  ]
})

// ----- Cac bang -----
const withCount = (title, n) => (n ? `${title} (${n})` : title)
const tabs = computed(() => [
  { value: 'pending', title: withCount('Nạp / rút chờ duyệt', summary.value?.pendingRequests) },
  { value: 'transfers', title: withCount('Chờ xác nhận chuyển khoản', summary.value?.pendingTransfers) },
  { value: 'transactions', title: 'Sổ giao dịch' },
  { value: 'workers', title: 'Ví nhân viên' },
  { value: 'requests', title: 'Lịch sử nạp / rút' },
])
const REQUEST_HEADERS = [
  { title: 'Gửi lúc', key: 'createdAt' },
  { title: 'Nhân viên', key: 'workerName' },
  { title: 'Loại', key: 'type' },
  { title: 'Số tiền', key: 'amount', align: 'end' },
]
const TABLES = {
  pending: {
    fetch: (p) => listWalletRequests({ ...p, status: 'Pending' }),
    empty: 'Không có yêu cầu nào chờ duyệt',
    headers: [...REQUEST_HEADERS, { title: 'Số dư ví', key: 'balance', align: 'end' }, { title: '', key: 'actions', align: 'end' }],
  },
  transfers: {
    fetch: (p) => listAdminBookings({ ...p, awaitingTransfer: true }),
    empty: 'Không có đơn nào chờ xác nhận',
    headers: [
      { title: 'Đơn', key: 'bookingCode' },
      { title: 'Khách', key: 'customerName' },
      { title: 'Nhân viên', key: 'workerName' },
      { title: 'Khách chuyển', key: 'totalPrice', align: 'end' },
      { title: '', key: 'actions', align: 'end' },
    ],
  },
  transactions: {
    fetch: listWalletTransactions,
    empty: 'Chưa có giao dịch nào',
    headers: [
      { title: 'Thời gian', key: 'createdAt' },
      { title: 'Nhân viên', key: 'workerName' },
      { title: 'Nội dung', key: 'content' },
      { title: 'Giá trị đơn', key: 'grossAmount', align: 'end' },
      { title: 'Hoa hồng', key: 'commissionAmount', align: 'end' },
      { title: 'Thay đổi ví', key: 'change', align: 'end' },
    ],
  },
  workers: {
    fetch: listWorkerWallets,
    empty: 'Chưa có nhân viên nào',
    itemValue: 'workerId',
    headers: [
      { title: 'Nhân viên', key: 'fullName' },
      { title: 'Số đơn đã tính', key: 'settledBookings', align: 'end' },
      { title: 'Hoa hồng', key: 'totalCommission', align: 'end' },
      { title: 'Số dư ví', key: 'balance', align: 'end' },
    ],
  },
  requests: {
    fetch: (p) => listWalletRequests(p),
    empty: 'Chưa có yêu cầu nào',
    headers: [...REQUEST_HEADERS, { title: 'Trạng thái', key: 'status' }],
  },
}
const tab = ref('pending')
const table = computed(() => TABLES[tab.value])
const page = ref(1)
const pageSize = ref(20)
const items = ref([])
const total = ref(0)
const loading = ref(false)
const listError = ref('')

async function load() {
  const current = tab.value
  loading.value = true
  listError.value = ''
  try {
    const result = await table.value.fetch({ page: page.value, pageSize: pageSize.value })
    if (tab.value !== current) return // da chuyen tab trong luc cho
    items.value = result.items
    total.value = result.total
  } catch (e) {
    if (tab.value === current) listError.value = getErrorMessage(e)
  } finally {
    if (tab.value === current) loading.value = false
  }
}
// Doi tab: bang duoc dung lai (key) va tu phat "load"
function changeTab(value) {
  if (value === tab.value) return
  tab.value = value
  page.value = 1
  items.value = []
  total.value = 0
}

// ----- Duyet / tu choi / xac nhan chuyen khoan -----
const action = ref(null) // { kind: 'approve' | 'reject' | 'transfer', item }
const open = ref(false)
const reason = ref('')
const saving = ref(false)
const error = ref('')
const fieldErrors = ref({})

const dialog = computed(() => {
  const { kind, item } = action.value ?? {}
  if (kind === 'transfer') return { title: 'Đã nhận tiền chuyển khoản?', button: 'Đã nhận tiền', color: 'primary' }
  if (kind === 'reject') return { title: `Từ chối ${WALLET_REQUEST_TYPES[item.type].toLowerCase()}?`, button: 'Từ chối', color: 'error' }
  if (kind === 'approve') return { title: `Duyệt ${WALLET_REQUEST_TYPES[item.type].toLowerCase()}?`, button: 'Duyệt', color: 'primary' }
  return { title: '', button: '', color: 'primary' }
})

function ask(kind, item) {
  action.value = { kind, item }
  reason.value = ''
  error.value = ''
  fieldErrors.value = {}
  open.value = true
}

async function submit() {
  const { kind, item } = action.value
  saving.value = true
  error.value = ''
  fieldErrors.value = {}
  try {
    if (kind === 'transfer') await confirmTransfer(item.id)
    else if (kind === 'approve') await approveWalletRequest(item.id)
    else await rejectWalletRequest(item.id, reason.value.trim())
    open.value = false
    notify.success(kind === 'reject' ? 'Đã từ chối yêu cầu.' : 'Đã cập nhật ví của nhân viên.')
    if (items.value.length === 1 && page.value > 1) page.value -= 1 // dong cuoi cua trang; bang tu phat "load"
    else load()
    loadSummary()
  } catch (e) {
    error.value = getErrorMessage(e)
    fieldErrors.value = getFieldErrors(e)
    if (e?.response?.status === 409) { load(); loadSummary() }
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <h1 class="text-h5">Ví và hoa hồng</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">Hoa hồng của HomeClean và tiền trong ví của từng nhân viên.</p>

  <div class="tiles mb-6">
    <v-card v-for="t in tiles" :key="t.label" class="pa-4">
      <div class="text-body-2 text-medium-emphasis">{{ t.label }}</div>
      <div class="text-h6 my-1" data-testid="tile-value">{{ t.value ?? '—' }}</div>
      <div class="text-caption text-medium-emphasis">{{ t.hint }}</div>
    </v-card>
  </div>

  <StatusTabs :model-value="tab" :items="tabs" class="mb-4" @update:model-value="changeTab" />
  <v-card>
    <v-card-text>
      <v-alert v-if="listError" type="error" variant="tonal" density="compact" class="mb-4">{{ listError }}</v-alert>
      <DataTable
        :key="tab"
        v-model:page="page"
        v-model:page-size="pageSize"
        :headers="table.headers"
        :items="items"
        :item-value="table.itemValue ?? 'id'"
        :total="total"
        :loading="loading"
        :no-data-text="table.empty"
        @load="load"
      >
        <template #[`item.createdAt`]="{ item }">{{ formatDateTime(item.createdAt) }}</template>
        <template #[`item.workerName`]="{ item }">
          <div>{{ item.workerName }}</div>
          <div v-if="item.workerPhone" class="text-caption text-medium-emphasis">{{ item.workerPhone }}</div>
        </template>
        <template #[`item.fullName`]="{ item }">
          <div>{{ item.fullName }}</div>
          <div class="text-caption text-medium-emphasis">{{ item.phone }}</div>
        </template>
        <template #[`item.type`]="{ item }">
          <div>{{ WALLET_REQUEST_TYPES[item.type] }}</div>
          <div v-if="item.bankInfo" class="text-caption text-medium-emphasis">{{ item.bankInfo }}</div>
        </template>
        <template #[`item.amount`]="{ item }"><strong>{{ formatMoney(item.amount) }}</strong></template>
        <template #[`item.status`]="{ item }">
          <v-chip :color="WALLET_REQUEST_STATUS[item.status]?.color" variant="tonal" size="small">{{ WALLET_REQUEST_STATUS[item.status]?.text }}</v-chip>
          <div v-if="item.adminNote" class="text-caption mt-1">{{ item.adminNote }}</div>
        </template>
        <template #[`item.balance`]="{ item }">
          <span :class="{ 'text-error': item.balance < 0 }">{{ formatMoney(item.balance) }}</span>
        </template>
        <template #[`item.bookingCode`]="{ item }">
          <router-link class="text-primary" :to="{ name: 'admin-booking-detail', params: { id: item.id } }">{{ item.bookingCode }}</router-link>
          <div class="text-caption text-medium-emphasis">{{ item.serviceName }}</div>
        </template>
        <template #[`item.totalPrice`]="{ item }"><strong>{{ formatMoney(item.totalPrice) }}</strong></template>
        <template #[`item.content`]="{ item }">
          <div>{{ WALLET_TX_TYPES[item.type] }}</div>
          <router-link v-if="item.bookingId" class="text-caption text-primary" :to="{ name: 'admin-booking-detail', params: { id: item.bookingId } }">
            {{ item.bookingCode }} · {{ item.serviceName }}
          </router-link>
        </template>
        <template #[`item.grossAmount`]="{ item }">{{ item.bookingId ? formatMoney(item.grossAmount) : '—' }}</template>
        <template #[`item.commissionAmount`]="{ item }">{{ item.bookingId ? formatMoney(item.commissionAmount) : '—' }}</template>
        <template #[`item.change`]="{ item }">
          <strong :class="item.amount < 0 ? 'text-error' : 'text-success'">{{ formatSignedMoney(item.amount) }}</strong>
        </template>
        <template #[`item.totalCommission`]="{ item }">{{ formatMoney(item.totalCommission) }}</template>
        <template #[`item.actions`]="{ item }">
          <v-btn v-if="tab === 'transfers'" color="primary" variant="tonal" size="small" @click="ask('transfer', item)">Đã nhận tiền</v-btn>
          <div v-else class="d-flex ga-2 justify-end">
            <v-btn color="error" variant="text" size="small" @click="ask('reject', item)">Từ chối</v-btn>
            <v-btn color="primary" variant="tonal" size="small" @click="ask('approve', item)">Duyệt</v-btn>
          </div>
        </template>
      </DataTable>
    </v-card-text>
  </v-card>

  <FormDialog
    v-model="open"
    :title="dialog.title"
    :submit-text="dialog.button"
    :submit-color="dialog.color"
    cancel-text="Đóng"
    :loading="saving"
    :error="error"
    @submit="submit"
  >
    <template v-if="action">
      <p v-if="action.kind === 'transfer'">
        Xác nhận tài khoản HomeClean đã nhận <strong>{{ formatMoney(action.item.totalPrice) }}</strong>
        của đơn {{ action.item.bookingCode }}. Ví của {{ action.item.workerName }} được cộng phần còn lại sau hoa hồng. Không hoàn tác được.
      </p>
      <p v-else-if="action.kind === 'approve' && action.item.type === 'Withdrawal'">
        Hãy chuyển <strong>{{ formatMoney(action.item.amount) }}</strong> tới <strong>{{ action.item.bankInfo }}</strong> trước,
        rồi bấm Duyệt. Ví của {{ action.item.workerName }} bị trừ số tiền này. Không hoàn tác được.
      </p>
      <p v-else-if="action.kind === 'approve'">
        Xác nhận tài khoản HomeClean đã nhận <strong>{{ formatMoney(action.item.amount) }}</strong> từ {{ action.item.workerName }}
        ({{ action.item.workerPhone }}). Ví được cộng số tiền này. Không hoàn tác được.
      </p>
      <template v-else>
        <p class="mb-3">{{ action.item.workerName }} xin {{ WALLET_REQUEST_TYPES[action.item.type].toLowerCase() }} {{ formatMoney(action.item.amount) }}. Số dư ví giữ nguyên.</p>
        <v-textarea
          v-model="reason"
          label="Lý do từ chối (nhân viên sẽ thấy)"
          rows="2"
          auto-grow
          counter="500"
          autofocus
          :rules="[rules.required('Vui lòng nhập lý do'), rules.minLength(5), rules.maxLength(500)]"
          :error-messages="fieldErrors.reason"
        />
      </template>
    </template>
  </FormDialog>
</template>

<style scoped>
.tiles {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}
@media (min-width: 960px) {
  .tiles {
    grid-template-columns: repeat(4, minmax(0, 1fr));
    gap: 16px;
  }
}
</style>
