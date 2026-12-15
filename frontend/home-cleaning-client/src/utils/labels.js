// Nhan tieng Viet + mau cho cac trang thai. Moi trang chi lay tu day, khong tu viet lai.

export const WORKER_STATUS = {
  Pending: { text: 'Chờ duyệt', color: 'info' },
  Approved: { text: 'Đã duyệt', color: 'success' },
  Rejected: { text: 'Bị từ chối', color: 'error' },
  Suspended: { text: 'Tạm ngưng', color: 'warning' },
}

export function workerStatus(status) {
  return WORKER_STATUS[status] ?? { text: status ?? '—', color: 'grey' }
}

// ---------- Dich vu: cach tinh gia (D01, D02, D37) ----------
export const PRICING_TYPES = {
  Fixed: { text: 'Trọn gói', unit: 'gói' },
  PerHour: { text: 'Theo giờ', unit: 'giờ' },
  PerSqm: { text: 'Theo m²', unit: 'm²' },
}
export const PRICING_TYPE_OPTIONS = Object.entries(PRICING_TYPES).map(([value, p]) => ({ value, title: p.text }))

const moneyFormat = new Intl.NumberFormat('vi-VN')
export function formatMoney(value) {
  // \u00A0: dau cach khong ngat dong, de "đ" khong rot xuong dong duoi
  return value === null || value === undefined ? '—' : `${moneyFormat.format(value)}\u00A0đ`
}

export function formatNumber(value) {
  return value === null || value === undefined ? '—' : moneyFormat.format(value)
}

// "120.000 đ / giờ", "450.000 đ / gói"
export function priceText(service) {
  return `${formatMoney(service.price)} / ${PRICING_TYPES[service.pricingType]?.unit ?? ''}`
}

// 90 -> "1 giờ 30 phút"
export function formatMinutes(minutes) {
  const h = Math.floor(minutes / 60)
  const m = minutes % 60
  return [h ? `${h} giờ` : '', m ? `${m} phút` : ''].filter(Boolean).join(' ') || '0 phút'
}

// Fixed: tong thoi gian; PerHour/PerSqm: thoi gian cho moi don vi (D02)
export function durationText(service) {
  if (service.pricingType === 'Fixed') return `Khoảng ${formatMinutes(service.durationMinutes)}`
  // Theo gio, 60 phut/gio -> lam dung so gio khach dat (tranh cau "1 gio cho moi gio")
  if (service.pricingType === 'PerHour' && service.durationMinutes === 60) return 'Đúng số giờ bạn đặt'
  return `${formatMinutes(service.durationMinutes)} cho mỗi ${PRICING_TYPES[service.pricingType]?.unit}`
}

// Ban cho trang cong khai: dich vu theo m² tinh theo dien tich, khong ghi so phut moi m² (D55)
export function publicDurationText(service) {
  return service.pricingType === 'PerSqm' ? 'Tuỳ theo diện tích' : durationText(service)
}

// "Đặt từ 2 đến 8 giờ" (khong ap dung cho tron goi)
export function quantityText(service) {
  if (service.pricingType === 'Fixed' || service.minQuantity == null) return ''
  const unit = PRICING_TYPES[service.pricingType]?.unit
  return `Đặt từ ${formatNumber(service.minQuantity)} đến ${formatNumber(service.maxQuantity)} ${unit}`
}

// ---------- Don dat lich (D40-D42) ----------
export const BOOKING_STATUS = {
  Pending: { text: 'Đang tìm nhân viên', color: 'warning', icon: 'mdi-account-search-outline' },
  Confirmed: { text: 'Đã có nhân viên', color: 'primary', icon: 'mdi-account-check-outline' },
  InProgress: { text: 'Đang làm', color: 'info', icon: 'mdi-progress-clock' },
  Completed: { text: 'Hoàn thành', color: 'success', icon: 'mdi-check-circle-outline' },
  Cancelled: { text: 'Đã huỷ', color: 'error', icon: 'mdi-close-circle-outline' },
  Expired: { text: 'Hết hạn', color: 'grey', icon: 'mdi-timer-off-outline' },
}

export function bookingStatus(status) {
  return BOOKING_STATUS[status] ?? { text: status ?? '—', color: 'grey', icon: 'mdi-help-circle-outline' }
}

// Cung trang thai nhung nhin tu phia nhan vien (D45)
const WORKER_JOB_TEXT = {
  Pending: 'Chờ nhận',
  Confirmed: 'Đã nhận – sắp làm',
  InProgress: 'Đang làm',
  Completed: 'Hoàn thành',
  Cancelled: 'Đã huỷ', // khach hoac Admin huy (D51) -> chi tiet ghi ro ai huy
  Expired: 'Hết hạn',
}

export function jobStatus(status) {
  const base = bookingStatus(status)
  return { ...base, text: WORKER_JOB_TEXT[status] ?? base.text }
}

export const PAYMENT_METHODS = {
  Cash: 'Tiền mặt khi xong việc',
  BankTransfer: 'Chuyển khoản cho HomeClean',
}

export const PAYMENT_STATUS = {
  Unpaid: 'Chưa thanh toán',
  Paid: 'Đã thanh toán',
}

// ---------- Vi nhan vien (D56) ----------
export const WALLET_TX_TYPES = {
  CashCommission: 'Hoa hồng đơn tiền mặt',
  TransferIncome: 'Tiền công đơn chuyển khoản',
  Deposit: 'Nạp tiền vào ví',
  Withdrawal: 'Rút tiền về tài khoản',
}

export const WALLET_REQUEST_TYPES = { Deposit: 'Nạp tiền', Withdrawal: 'Rút tiền' }

export const WALLET_REQUEST_STATUS = {
  Pending: { text: 'Chờ duyệt', color: 'warning' },
  Approved: { text: 'Đã duyệt', color: 'success' },
  Rejected: { text: 'Từ chối', color: 'error' },
}

// 190000 -> "+190.000 đ"; -10000 -> "-10.000 đ"
export function formatSignedMoney(value) {
  return (value > 0 ? '+' : '') + formatMoney(value)
}

// 0.05 -> "5%"
export function formatPercent(rate) {
  return `${moneyFormat.format(Math.round(rate * 10000) / 100)}%`
}

export const CANCELLED_BY = {
  Customer: 'Bạn',
  Worker: 'Nhân viên',
  Admin: 'Quản trị viên',
  System: 'Hệ thống',
}

// Ai doi trang thai trong lich su don (null = he thong)
export function actorText(role) {
  if (!role) return 'Hệ thống'
  return { Customer: 'Bạn', Worker: 'Nhân viên', Admin: 'Quản trị viên' }[role] ?? role
}

// "2,5 giờ", "45 m²", "Trọn gói"
export function quantityUnitText(pricingType, quantity) {
  if (pricingType === 'Fixed') return 'Trọn gói'
  return `${formatNumber(quantity)} ${PRICING_TYPES[pricingType]?.unit ?? ''}`
}

const VN_TZ = 'Asia/Ho_Chi_Minh'

// Backend tra UTC co the thieu "Z" -> them vao de trinh duyet khong hieu nham la gio may
function toDate(value) {
  const text = typeof value === 'string' && !/[zZ]|[+-]\d\d:\d\d$/.test(value) ? `${value}Z` : value
  return new Date(text)
}

// Ngay gio theo gio Viet Nam (backend tra UTC)
export function formatDateTime(value) {
  if (!value) return '—'
  return toDate(value).toLocaleString('vi-VN', {
    timeZone: VN_TZ,
    day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit',
  })
}

export function formatTime(value) {
  if (!value) return '—'
  return toDate(value).toLocaleTimeString('vi-VN', { timeZone: VN_TZ, hour: '2-digit', minute: '2-digit' })
}

// "Thứ Ba, 16/12/2026"
export function formatDateLong(value) {
  if (!value) return '—'
  const text = toDate(value).toLocaleDateString('vi-VN', {
    timeZone: VN_TZ, weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric',
  })
  return text.charAt(0).toUpperCase() + text.slice(1)
}

// "Thứ Ba, 16/12/2026 · 09:00 – 11:30"
export function formatSchedule(start, end) {
  return `${formatDateLong(start)} · ${formatTime(start)} – ${formatTime(end)}`
}

// Ngay hom nay theo gio VN dang "YYYY-MM-DD" (+ so ngay)
export function vnDateString(addDays = 0) {
  const d = new Date(Date.now() + addDays * 86_400_000)
  return new Intl.DateTimeFormat('en-CA', { timeZone: VN_TZ }).format(d)
}
