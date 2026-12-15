<script setup>
import { computed, ref } from 'vue'
import DataTable from '../../components/common/DataTable.vue'
import FormDialog from '../../components/common/FormDialog.vue'
import StatusTabs from '../../components/common/StatusTabs.vue'
import { useNotifyStore } from '../../stores/notify'
import {
  createWalletRequest, getMyWallet, listMyWalletRequests, listMyWalletTransactions,
} from '../../services/walletApi'
import { getErrorMessage, getFieldErrors } from '../../utils/apiError'
import {
  WALLET_REQUEST_STATUS, WALLET_REQUEST_TYPES, WALLET_TX_TYPES, formatDateTime, formatMoney, formatPercent, formatSignedMoney,
} from '../../utils/labels'

// Vi cua nhan vien (D56): don tien mat bi tru 5%, don chuyen khoan duoc cong 95% khi Admin xac nhan.
const notify = useNotifyStore()

const wallet = ref(null)
const walletError = ref('')
async function loadWallet() {
  walletError.value = ''
  try {
    wallet.value = await getMyWallet()
  } catch (e) {
    walletError.value = getErrorMessage(e)
  }
}
loadWallet()

const tiles = computed(() => {
  const w = wallet.value
  return [
    { label: 'Giá trị các đơn đã tính', value: w && formatMoney(w.totalGross), hint: w && `${w.settledBookings} đơn` },
    { label: `Hoa hồng HomeClean (${w ? formatPercent(w.commissionRate) : '5%'})`, value: w && formatMoney(w.totalCommission), hint: 'Tính trên từng đơn hoàn thành' },
    { label: 'Đã rút', value: w && formatMoney(w.totalWithdrawn), hint: 'Về tài khoản của bạn' },
  ]
})

// ----- Lich su -----
const TABS = [
  { value: 'transactions', title: 'Biến động số dư' },
  { value: 'requests', title: 'Yêu cầu nạp / rút' },
]
const TX_HEADERS = [
  { title: 'Thời gian', key: 'createdAt' },
  { title: 'Nội dung', key: 'content' },
  { title: 'Giá trị đơn', key: 'grossAmount', align: 'end' },
  { title: 'Hoa hồng', key: 'commissionAmount', align: 'end' },
  { title: 'Thay đổi ví', key: 'amount', align: 'end' },
]
const REQUEST_HEADERS = [
  { title: 'Gửi lúc', key: 'createdAt' },
  { title: 'Loại', key: 'type' },
  { title: 'Số tiền', key: 'amount', align: 'end' },
  { title: 'Trạng thái', key: 'status' },
]
const tab = ref('transactions')
const page = ref(1)
const pageSize = ref(10)
const items = ref([])
const total = ref(0)
const loading = ref(false)
const listError = ref('')

async function load() {
  const current = tab.value
  loading.value = true
  listError.value = ''
  try {
    const fetchPage = current === 'requests' ? listMyWalletRequests : listMyWalletTransactions
    const result = await fetchPage({ page: page.value, pageSize: pageSize.value })
    if (tab.value !== current) return // da chuyen tab trong luc cho
    items.value = result.items
    total.value = result.total
  } catch (e) {
    listError.value = getErrorMessage(e)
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

// ----- Gui yeu cau -----
const open = ref(false)
const type = ref('Withdrawal')
const amount = ref(null)
const saving = ref(false)
const error = ref('')
const fieldErrors = ref({})
const isWithdraw = computed(() => type.value === 'Withdrawal')

function openRequest(kind) {
  type.value = kind
  // Dang no: goi y nap dung so no (khong duoi muc toi thieu)
  amount.value = kind === 'Deposit' && wallet.value.balance < 0
    ? Math.max(-wallet.value.balance, wallet.value.minRequestAmount)
    : null
  error.value = ''
  fieldErrors.value = {}
  open.value = true
}

const amountRule = (v) => {
  const n = Number(v)
  if (v === null || v === '' || !Number.isInteger(n)) return 'Nhập số tiền, không có phần lẻ'
  if (n < wallet.value.minRequestAmount) return `Tối thiểu ${formatMoney(wallet.value.minRequestAmount)}`
  if (n > 100000000) return `Tối đa ${formatMoney(100000000)}`
  return !isWithdraw.value || n <= wallet.value.balance || `Số dư chỉ còn ${formatMoney(wallet.value.balance)}`
}

async function submit() {
  saving.value = true
  error.value = ''
  fieldErrors.value = {}
  try {
    await createWalletRequest(type.value, Number(amount.value))
    open.value = false
    notify.success('Đã gửi yêu cầu. Quản trị viên sẽ xử lý.')
    loadWallet()
    if (tab.value === 'requests') load()
    else changeTab('requests')
  } catch (e) {
    error.value = getErrorMessage(e)
    fieldErrors.value = getFieldErrors(e)
    loadWallet()
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <h1 class="text-h5">Ví của tôi</h1>
  <p class="text-body-2 text-medium-emphasis mt-1 mb-5">
    Đơn tiền mặt: bạn cầm đủ tiền, ví bị trừ hoa hồng. Đơn chuyển khoản: HomeClean nhận tiền rồi cộng phần của bạn vào ví.
  </p>

  <v-alert v-if="walletError" type="error" variant="tonal" class="mb-5">
    {{ walletError }}
    <template #append><v-btn variant="text" @click="loadWallet">Thử lại</v-btn></template>
  </v-alert>

  <div class="top mb-6">
    <v-card class="pa-5 balance" color="primary-soft">
      <div>
        <div class="text-body-2 text-medium-emphasis">Số dư</div>
        <div class="text-h4 font-weight-bold my-1" :class="wallet?.balance < 0 ? 'text-error' : 'text-primary'" data-testid="balance">
          {{ wallet ? formatMoney(wallet.balance) : '—' }}
        </div>
        <div v-if="wallet?.balance < 0" class="text-body-2">
          <template v-if="wallet.reachedDebtLimit">Bạn đang nợ từ {{ formatMoney(wallet.maxDebt) }} nên chưa nhận được việc mới. Hãy nạp tiền vào ví.</template>
          <template v-else>Bạn đang nợ hoa hồng. Nợ tới {{ formatMoney(wallet.maxDebt) }} thì không nhận được việc mới.</template>
        </div>
        <div v-if="wallet?.pendingWithdrawal" class="text-body-2">Đang chờ rút {{ formatMoney(wallet.pendingWithdrawal) }}</div>
        <div v-if="wallet?.pendingDeposit" class="text-body-2">Đang chờ nạp {{ formatMoney(wallet.pendingDeposit) }}</div>
      </div>
      <div class="d-flex flex-wrap ga-2">
        <v-btn
          color="primary" variant="flat" prepend-icon="mdi-bank-transfer-out"
          :disabled="!wallet || wallet.balance < wallet.minRequestAmount || wallet.pendingWithdrawal > 0"
          @click="openRequest('Withdrawal')"
        >
          Rút tiền
        </v-btn>
        <v-btn
          color="primary" variant="outlined" prepend-icon="mdi-bank-transfer-in"
          :disabled="!wallet || wallet.pendingDeposit > 0" @click="openRequest('Deposit')"
        >
          Nạp tiền
        </v-btn>
      </div>
    </v-card>
    <v-card v-for="t in tiles" :key="t.label" class="pa-4">
      <div class="text-body-2 text-medium-emphasis">{{ t.label }}</div>
      <div class="text-h6 my-1">{{ t.value ?? '—' }}</div>
      <div class="text-caption text-medium-emphasis">{{ t.hint }}</div>
    </v-card>
  </div>

  <StatusTabs :model-value="tab" :items="TABS" class="mb-4" @update:model-value="changeTab" />
  <v-card>
    <v-card-text>
      <v-alert v-if="listError" type="error" variant="tonal" density="compact" class="mb-4">{{ listError }}</v-alert>
      <DataTable
        :key="tab"
        v-model:page="page"
        v-model:page-size="pageSize"
        :headers="tab === 'requests' ? REQUEST_HEADERS : TX_HEADERS"
        :items="items"
        :total="total"
        :loading="loading"
        :no-data-text="tab === 'requests' ? 'Chưa có yêu cầu nào' : 'Chưa có biến động nào'"
        @load="load"
      >
        <template #[`item.createdAt`]="{ item }">{{ formatDateTime(item.createdAt) }}</template>
        <template #[`item.content`]="{ item }">
          <div>{{ WALLET_TX_TYPES[item.type] }}</div>
          <router-link v-if="item.bookingId" class="text-caption text-primary" :to="{ name: 'worker-my-job-detail', params: { id: item.bookingId } }">
            {{ item.bookingCode }} · {{ item.serviceName }}
          </router-link>
        </template>
        <template #[`item.grossAmount`]="{ item }">{{ item.bookingId ? formatMoney(item.grossAmount) : '—' }}</template>
        <template #[`item.commissionAmount`]="{ item }">{{ item.bookingId ? formatMoney(item.commissionAmount) : '—' }}</template>
        <template #[`item.amount`]="{ item }">
          <span v-if="tab === 'requests'">{{ formatMoney(item.amount) }}</span>
          <strong v-else :class="item.amount < 0 ? 'text-error' : 'text-success'">{{ formatSignedMoney(item.amount) }}</strong>
        </template>
        <template #[`item.type`]="{ item }">
          <div>{{ WALLET_REQUEST_TYPES[item.type] }}</div>
          <div v-if="item.bankInfo" class="text-caption text-medium-emphasis">{{ item.bankInfo }}</div>
        </template>
        <template #[`item.status`]="{ item }">
          <v-chip :color="WALLET_REQUEST_STATUS[item.status]?.color" variant="tonal" size="small">{{ WALLET_REQUEST_STATUS[item.status]?.text }}</v-chip>
          <div v-if="item.adminNote" class="text-caption mt-1">Lý do: {{ item.adminNote }}</div>
        </template>
      </DataTable>
    </v-card-text>
  </v-card>

  <FormDialog
    v-if="wallet"
    v-model="open"
    :title="isWithdraw ? 'Rút tiền về tài khoản' : 'Nạp tiền vào ví'"
    submit-text="Gửi yêu cầu"
    :loading="saving"
    :error="error"
    @submit="submit"
  >
    <template v-if="isWithdraw">
      <v-alert v-if="!wallet.bankInfo" type="warning" variant="tonal" density="compact" class="mb-4">
        Bạn chưa có tài khoản nhận tiền.
        <router-link :to="{ name: 'worker-work-profile' }">Thêm trong hồ sơ nhân viên</router-link>
      </v-alert>
      <p v-else class="mb-4">Chuyển về: <strong>{{ wallet.bankInfo }}</strong></p>
    </template>
    <p v-else class="mb-4">
      Chuyển khoản tới <strong>{{ wallet.platformBankInfo || 'tài khoản HomeClean (liên hệ quản trị viên)' }}</strong>
      với nội dung là số điện thoại của bạn, rồi gửi yêu cầu này.
    </p>
    <v-text-field
      v-model="amount"
      type="number"
      label="Số tiền (đ)"
      min="0"
      step="10000"
      autofocus
      :hint="isWithdraw ? `Số dư ${formatMoney(wallet.balance)}` : 'Ví được cộng sau khi quản trị viên xác nhận đã nhận tiền'"
      persistent-hint
      :rules="[amountRule]"
      :error-messages="fieldErrors.amount"
    />
  </FormDialog>
</template>

<style scoped>
.top {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 12px;
}
.balance {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}
@media (min-width: 960px) {
  .top {
    grid-template-columns: repeat(3, minmax(0, 1fr));
    gap: 16px;
  }
  .balance { grid-column: 1 / -1; }
}
</style>
