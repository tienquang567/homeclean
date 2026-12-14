// Quy tac kiem tra o form, TRUNG voi backend (Application/Auth/AuthDtos.cs - ValidationPatterns, D24).
// Backend van kiem tra lai; o day chi de bao loi som cho nguoi dung.
export const PASSWORD_RE = /^(?=.*\p{L})(?=.*\d).{8,100}$/u
export const PHONE_RE = /^(0|\+84)\d{9,10}$/
const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

const isEmpty = (v) => v === null || v === undefined || String(v).trim() === ''

export const rules = {
  required: (message = 'Không được để trống') => (v) => !isEmpty(v) || message,
  email: (v) => isEmpty(v) || EMAIL_RE.test(String(v).trim()) || 'Email không hợp lệ',
  phone: (v) => isEmpty(v) || PHONE_RE.test(String(v).trim()) || 'Số điện thoại không hợp lệ (ví dụ 0912345678)',
  password: (v) => isEmpty(v) || PASSWORD_RE.test(v) || 'Mật khẩu 8–100 ký tự, gồm cả chữ và số',
  minLength: (n) => (v) => isEmpty(v) || String(v).trim().length >= n || `Tối thiểu ${n} ký tự`,
  maxLength: (n) => (v) => isEmpty(v) || String(v).length <= n || `Tối đa ${n} ký tự`,
  sameAs: (getOther, message = 'Mật khẩu nhập lại không khớp') => (v) => v === getOther() || message,
}
