<script setup>
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import { BLUR_RADIUS_M, HANOI_BOUNDS, HANOI_CENTER } from '../../utils/geo'

// Ban do dung chung (D57): Leaflet dong goi san, anh nen OpenStreetMap (can mang).
// Nap bang defineAsyncComponent / import() de trang khong co ban do khong phai tai Leaflet.
const props = defineProps({
  /** Diem ghim chinh { lat, lng } */
  pin: { type: Object, default: null },
  /** Bam vao ban do hoac keo ghim de doi vi tri */
  editable: { type: Boolean, default: false },
  /** [{ id, lat, lng, title, text?, approx? }]: approx = vong tron vi tri gan dung thay cho diem */
  markers: { type: Array, default: () => [] },
  /** Dua ban do toi day khi chua co ghim */
  focus: { type: Object, default: null },
  height: { type: Number, default: 260 },
  label: { type: String, default: 'Bản đồ' },
})
const emit = defineEmits(['update:pin', 'select'])

const el = ref(null)
const tilesFailed = ref(false)
let map = null
let pinMarker = null
let layer = null
let shownIds = ''
let resizer = null

const icon = (kind, text = '') => L.divIcon({
  className: `map-marker map-marker--${kind}`,
  html: kind === 'pin' ? '<i class="mdi mdi-map-marker"></i>' : `<span>${Number(text) || ''}</span>`,
  iconSize: kind === 'pin' ? [40, 40] : [28, 28],
  iconAnchor: kind === 'pin' ? [20, 37] : [14, 14],
})

function setPin({ lat, lng }) {
  emit('update:pin', { lat: Number(lat.toFixed(6)), lng: Number(lng.toFixed(6)) })
}

function drawPin() {
  if (!props.pin) {
    pinMarker?.remove()
    pinMarker = null
    return
  }
  if (pinMarker) {
    pinMarker.setLatLng(props.pin)
    return
  }
  pinMarker = L.marker(props.pin, { icon: icon('pin'), draggable: props.editable, title: 'Vị trí đã ghim', zIndexOffset: 1000 }).addTo(map)
  pinMarker.on('dragend', () => setPin(pinMarker.getLatLng()))
}

// Ten nguoi / ten dich vu dua vao bang textContent, khong ghep HTML
function tooltip(text) {
  const node = document.createElement('span')
  node.textContent = text
  return node
}

function drawMarkers() {
  layer.clearLayers()
  for (const m of props.markers) {
    const item = m.approx
      ? L.circle(m, { radius: BLUR_RADIUS_M, color: '#0F766E', weight: 2, fillOpacity: 0.2 })
      : L.marker(m, { icon: icon('number', m.text), title: m.title })
    item.bindTooltip(tooltip(m.title)).on('click', () => emit('select', m.id)).addTo(layer)
  }
}

function fit() {
  const points = [...props.markers, ...(props.pin ? [props.pin] : [])]
  if (points.length > 1) map.fitBounds(L.latLngBounds(points), { padding: [36, 36], maxZoom: 15 })
  else if (points.length) map.setView(points[0], 15)
  else map.setView(props.focus ?? HANOI_CENTER, props.focus ? 14 : 12)
}

onMounted(() => {
  map = L.map(el.value, {
    maxBounds: HANOI_BOUNDS,
    minZoom: 10,
    scrollWheelZoom: false, // khong chan cuon trang; phong to bang nut +/-
  })
  map.attributionControl.setPrefix(false)
  const tiles = L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>',
  })
  tiles.on('tileerror', () => { tilesFailed.value = true }).on('tileload', () => { tilesFailed.value = false })
  layer = L.layerGroup().addTo(map)
  fit()
  tiles.addTo(map)
  drawPin()
  drawMarkers()
  shownIds = props.markers.map((m) => m.id).join()
  if (props.editable) map.on('click', (e) => setPin(e.latlng))
  resizer = new ResizeObserver(() => map.invalidateSize())
  resizer.observe(el.value)
})
onBeforeUnmount(() => {
  resizer?.disconnect()
  map?.remove()
})

watch(() => props.pin, (pin) => {
  drawPin()
  if (pin && !map.getBounds().contains(pin)) map.setView(pin, 16)
})
watch(() => props.focus, () => { if (!props.pin) fit() })
// Danh sach tu tai lai moi 20 giay: chi canh lai khung nhin khi co viec them / bot
watch(() => props.markers, () => {
  drawMarkers()
  const ids = props.markers.map((m) => m.id).join()
  if (ids !== shownIds) fit()
  shownIds = ids
})
</script>

<template>
  <div>
    <div ref="el" class="map" :style="{ height: `${height}px` }" role="region" :aria-label="label" data-testid="map" />
    <p v-if="tilesFailed" class="text-caption text-error mt-1 mb-0">Không tải được ảnh bản đồ. Hãy kiểm tra kết nối mạng.</p>
  </div>
</template>

<style scoped>
.map {
  isolation: isolate; /* lop cua Leaflet co z-index toi 1000: khong de noi len tren thanh menu va hop thoai */
  border: 1px solid rgba(var(--v-border-color), 0.2);
  border-radius: 8px;
  overflow: hidden;
}
.map :deep(.map-marker--pin) {
  font-size: 40px;
  line-height: 40px;
  color: #dc2626;
  text-shadow: 0 1px 3px rgb(0 0 0 / 35%);
}
.map :deep(.map-marker--number) {
  display: grid;
  place-items: center;
  border: 2px solid #fff;
  border-radius: 50%;
  font: 700 13px inherit;
  color: #fff;
  background: rgb(var(--v-theme-primary));
  box-shadow: 0 1px 4px rgb(0 0 0 / 35%);
}
</style>
