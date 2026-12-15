// Mot cho duy nhat doi loi API -> thong bao tieng Viet theo "code" (D23, muc 12 thiet ke v2).
// Cac trang chi goi getErrorMessage / getFieldErrors, khong tu viet xu ly loi rieng.
const MESSAGES = {
  AUTH_INVALID_CREDENTIALS: 'Email hoặc mật khẩu không đúng.',
  AUTH_EMAIL_EXISTS: 'Email này đã được đăng ký.',
  AUTH_ACCOUNT_DISABLED: 'Tài khoản đã bị khoá. Vui lòng liên hệ quản trị viên.',
  AUTH_ACCOUNT_LOCKED: 'Tài khoản tạm thời bị khoá. Vui lòng thử lại sau.',
  AUTH_WRONG_PASSWORD: 'Mật khẩu hiện tại không đúng.',
  AUTH_REQUIRED: 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.',
  AUTH_FORBIDDEN: 'Bạn không có quyền thực hiện thao tác này.',
  RATE_LIMITED: 'Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút.',
  VALIDATION_FAILED: 'Dữ liệu chưa hợp lệ. Vui lòng kiểm tra lại.',
  NOT_FOUND: 'Không tìm thấy dữ liệu.',
  WORKER_NOT_APPROVED: 'Tài khoản nhân viên chưa được duyệt hoặc đang bị tạm ngưng.',
  WORKER_PROFILE_INCOMPLETE: 'Hồ sơ nhân viên chưa hoàn thiện (cần phần giới thiệu và ít nhất một khu vực).',
  WORKER_INVALID_TRANSITION: 'Không thể thực hiện thao tác này ở trạng thái hiện tại của nhân viên. Hãy tải lại trang.',
  SERVICE_NOT_AVAILABLE: 'Dịch vụ hiện không khả dụng.',
  BOOKING_TIME_INVALID: 'Thời gian đặt không hợp lệ.',
  BOOKING_QUANTITY_INVALID: 'Số lượng không hợp lệ.',
  BOOKING_SLOT_CONFLICT: 'Việc này trùng giờ với việc bạn đã nhận.',
  BOOKING_ALREADY_TAKEN: 'Đơn này đã có nhân viên khác nhận.',
  BOOKING_LIMIT_REACHED: 'Bạn đang có quá nhiều đơn chờ nhân viên nhận. Vui lòng chờ hoặc huỷ bớt.',
  BOOKING_INVALID_TRANSITION: 'Không thể thực hiện thao tác ở trạng thái hiện tại của đơn.',
  BOOKING_CANCEL_TOO_LATE: 'Đã quá thời hạn được huỷ đơn.',
  REVIEW_NOT_ALLOWED: 'Bạn không thể đánh giá đơn này.',
  REVIEW_DUPLICATE: 'Đơn này đã được đánh giá.',
  USER_LOCK_NOT_ALLOWED: 'Không thể khoá tài khoản quản trị viên.',
  WALLET_DEBT_LIMIT: 'Ví của bạn đang nợ quá mức cho phép. Hãy nạp tiền vào ví để nhận việc mới.',
  WALLET_REQUEST_PENDING: 'Đang có một yêu cầu cùng loại chờ duyệt.',
  WALLET_INSUFFICIENT_BALANCE: 'Số dư trong ví không đủ.',
  WALLET_BANK_INFO_REQUIRED: 'Hãy nhập tài khoản nhận tiền trong hồ sơ nhân viên trước khi rút.',
  WALLET_REQUEST_PROCESSED: 'Yêu cầu này đã được xử lý. Vui lòng tải lại trang.',
  FILE_INVALID: 'Tệp không hợp lệ.',
  CATEGORY_NAME_EXISTS: 'Tên danh mục đã tồn tại.',
  INTERNAL_ERROR: 'Hệ thống đang gặp lỗi. Vui lòng thử lại sau.',
}

const SERVER_DETAIL_CODES = new Set([
  'VALIDATION_FAILED', 'FILE_INVALID',
  // Dat lich (D40, D42): server noi ro sai gi, vd "Vui lòng đặt trước ít nhất 3 giờ.", "Số lượng phải từ 2 đến 8 giờ."
  'BOOKING_TIME_INVALID', 'BOOKING_QUANTITY_INVALID', 'BOOKING_LIMIT_REACHED', 'BOOKING_CANCEL_TOO_LATE',
  'BOOKING_INVALID_TRANSITION',
  // Nhan viec (D44): "Bạn đã nhận việc này rồi.", "... cách nhau ít nhất 30 phút", "... đang bị tạm ngưng ..."
  'BOOKING_ALREADY_TAKEN', 'BOOKING_SLOT_CONFLICT', 'WORKER_NOT_APPROVED',
  // Danh gia (D48): "Đã quá 14 ngày kể từ khi hoàn thành ...", "Bạn đã đánh giá đơn này rồi."
  'REVIEW_NOT_ALLOWED', 'REVIEW_DUPLICATE',
  // Vi (D56): cau cho nhan vien va cho Admin khac nhau
  'WALLET_DEBT_LIMIT', 'WALLET_REQUEST_PENDING', 'WALLET_INSUFFICIENT_BALANCE',
])

export function getErrorCode(error) {
  return error?.response?.data?.code ?? null
}

export function getErrorMessage(error, fallback = 'Đã có lỗi xảy ra. Vui lòng thử lại.') {
  if (!error?.response) {
    if (error?.code === 'ECONNABORTED') return 'Máy chủ phản hồi quá lâu. Vui lòng thử lại.'
    return 'Không kết nối được máy chủ. Vui lòng kiểm tra mạng.'
  }
  const code = getErrorCode(error)
  const data = error.response.data
  // Voi cac ma nay server tra cau cu the hon (vd "Ảnh tối đa 2 MB.", "Danh mục không tồn tại.") -> uu tien cau cua server
  if (SERVER_DETAIL_CODES.has(code) && data?.title && !data?.errors) return data.title
  return MESSAGES[code] || data?.title || fallback
}

// Loi theo tung truong tu ValidationProblemDetails: { Email: [...], "$.accountType": [...] } -> { email: [...], accountType: [...] }
export function getFieldErrors(error) {
  const errors = error?.response?.data?.errors
  if (!errors) return {}
  const result = {}
  for (const [key, messages] of Object.entries(errors)) {
    const name = key.replace(/^\$\.?/, '')
    if (!name || name === 'request') continue
    const field = name.charAt(0).toLowerCase() + name.slice(1)
    result[field] = messages
  }
  return result
}
