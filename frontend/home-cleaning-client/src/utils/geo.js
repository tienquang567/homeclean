// Vi tri (D57). Gioi han khop voi GeoRules o backend.
export const HANOI_BOUNDS = [[20.5, 105.2], [21.4, 106.1]]
export const HANOI_CENTER = { lat: 21.0285, lng: 105.8342 }

/** Ban kinh vong tron "khu vuc gan dung" cua viec chua nhan (GeoRules.BlurStep lech toi da ~400 m). */
export const BLUR_RADIUS_M = 400

// Tam gan dung cua tung quan: chi de dua ban do toi dung vung khi khach chon quan
const DISTRICT_CENTERS = {
  'Ba Đình': [21.0341, 105.8142],
  'Hoàn Kiếm': [21.0288, 105.8525],
  'Hai Bà Trưng': [21.0059, 105.8575],
  'Đống Đa': [21.013, 105.827],
  'Tây Hồ': [21.0707, 105.818],
  'Cầu Giấy': [21.0307, 105.79],
  'Thanh Xuân': [20.995, 105.808],
  'Hoàng Mai': [20.974, 105.86],
  'Long Biên': [21.045, 105.89],
  'Nam Từ Liêm': [21.013, 105.764],
  'Bắc Từ Liêm': [21.07, 105.76],
  'Hà Đông': [20.961, 105.766],
}

export function districtCenter(name) {
  const c = DISTRICT_CENTERS[name]
  return c ? { lat: c[0], lng: c[1] } : null
}

export const inHanoi = ({ lat, lng }) =>
  lat >= HANOI_BOUNDS[0][0] && lat <= HANOI_BOUNDS[1][0] && lng >= HANOI_BOUNDS[0][1] && lng <= HANOI_BOUNDS[1][1]

/** { lat, lng } hoac null tu hai cot toa do cua API */
export const toPoint = (lat, lng) => (lat == null || lng == null ? null : { lat, lng })

export const formatKm = (km) => `${km.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}\u00a0km`

/** Mo Google Maps chi duong toi diem nay (chi goi khi nguoi dung bam) */
export const directionsUrl = ({ lat, lng }) => `https://www.google.com/maps/dir/?api=1&destination=${lat},${lng}`

/** Vi tri hien tai cua trinh duyet. Chi chay tren https hoac localhost. Loi -> Error co cau tieng Viet. */
export function currentPosition() {
  return new Promise((resolve, reject) => {
    if (!navigator.geolocation || !window.isSecureContext) {
      reject(new Error('Trình duyệt không cho lấy vị trí ở địa chỉ này. Hãy bấm vào bản đồ để ghim.'))
      return
    }
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => resolve({ lat: coords.latitude, lng: coords.longitude }),
      (e) => reject(new Error(e.code === e.PERMISSION_DENIED
        ? 'Bạn chưa cho phép trang web lấy vị trí. Hãy bấm vào bản đồ để ghim.'
        : 'Không lấy được vị trí hiện tại. Hãy bấm vào bản đồ để ghim.')),
      { enableHighAccuracy: true, timeout: 10_000 },
    )
  })
}
