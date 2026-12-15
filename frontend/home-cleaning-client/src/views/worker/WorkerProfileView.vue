<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { useNotifyStore } from '../../stores/notify'
import LocationPicker from '../../components/map/LocationPicker.vue'
import { getDistricts } from '../../services/catalogApi'
import { getMyWorkerProfile, updateMyWorkerProfile } from '../../services/workerApi'
import { getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { districtCenter, toPoint } from '../../utils/geo'
import { rules } from '../../utils/validators'
import { workerStatus } from '../../utils/labels'

// Ho so nhan vien + khu vuc lam viec (WK-01). Quy tac giong backend: UpdateWorkerProfileRequest.
const auth = useAuthStore()
const notify = useNotifyStore()

const loading = ref(true)
const loadError = ref('')
const profile = ref(null)
const districts = ref([])

const form = ref(null)
const model = reactive({ introduction: '', experienceYears: 0, bankInfo: '', districtIds: [], base: null })
const saving = ref(false)
const saveError = ref('')
const fieldErrors = ref({})

// Chua ghim: dua ban do toi khu vuc lam viec dau tien
const mapFocus = computed(() => districtCenter(districts.value.find((d) => d.id === model.districtIds[0])?.name))

const status = computed(() => workerStatus(profile.value?.approvalStatus))

// Loi nhan cho tung trang thai (D35)
const statusHint = computed(() => {
  switch (profile.value?.approvalStatus) {
    case 'Pending':
      return profile.value.isProfileComplete
        ? 'Hồ sơ đã đủ thông tin, đang chờ quản trị viên duyệt.'
        : 'Hãy viết phần giới thiệu và chọn ít nhất một khu vực để quản trị viên có thể duyệt.'
    case 'Approved':
      return 'Bạn có thể sửa hồ sơ bất cứ lúc nào, không cần duyệt lại.'
    case 'Rejected':
      return 'Sửa hồ sơ theo lý do bên dưới rồi bấm "Lưu" — hồ sơ sẽ được gửi lại để duyệt.'
    case 'Suspended':
      return 'Tài khoản đang tạm ngưng nhận việc. Vui lòng liên hệ quản trị viên.'
    default:
      return ''
  }
})

function fillForm(p) {
  profile.value = p
  model.introduction = p.introduction ?? ''
  model.experienceYears = p.experienceYears ?? 0
  model.bankInfo = p.bankInfo ?? ''
  model.districtIds = p.districts.map((d) => d.id)
  model.base = toPoint(p.baseLatitude, p.baseLongitude)
}

async function load() {
  loading.value = true
  loadError.value = ''
  try {
    const [p, ds] = await Promise.all([getMyWorkerProfile(), getDistricts()])
    districts.value = ds
    fillForm(p)
  } catch (e) {
    loadError.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

async function save() {
  const { valid } = await form.value.validate()
  if (!valid) return
  saving.value = true
  saveError.value = ''
  fieldErrors.value = {}
  try {
    const wasRejected = profile.value.approvalStatus === 'Rejected'
    const updated = await updateMyWorkerProfile({
      introduction: model.introduction.trim(),
      experienceYears: Number(model.experienceYears) || 0,
      bankInfo: model.bankInfo?.trim() || null,
      districtIds: model.districtIds,
      baseLatitude: model.base?.lat ?? null,
      baseLongitude: model.base?.lng ?? null,
    })
    fillForm(updated)
    notify.success(wasRejected ? 'Đã lưu và gửi lại hồ sơ để duyệt.' : 'Đã lưu hồ sơ nhân viên.')
    auth.refreshMe().catch(() => {}) // cap nhat trang thai duyet o cac trang khac
  } catch (e) {
    saveError.value = getErrorMessage(e)
    fieldErrors.value = getFieldErrors(e)
  } finally {
    saving.value = false
  }
}

const experienceRule = (v) => (Number.isInteger(Number(v)) && v >= 0 && v <= 50) || 'Số năm kinh nghiệm từ 0 đến 50'
const districtRule = (v) => (Array.isArray(v) && v.length > 0) || 'Chọn ít nhất một khu vực làm việc'

onMounted(load)
</script>

<template>
  <h1 class="text-h5 mb-4">Hồ sơ nhân viên</h1>

  <v-progress-linear v-if="loading" indeterminate color="primary" />
  <v-alert v-else-if="loadError" type="error" variant="tonal">
    {{ loadError }}
    <template #append><v-btn variant="text" @click="load">Thử lại</v-btn></template>
  </v-alert>

  <v-row v-else-if="profile">
    <v-col cols="12" md="8" order="2" order-md="1">
      <v-card>
        <v-card-title>Thông tin nhận việc</v-card-title>
        <v-card-text>
          <v-alert v-if="saveError" type="error" variant="tonal" density="compact" class="mb-4">{{ saveError }}</v-alert>
          <v-form ref="form" @submit.prevent="save">
            <v-textarea
              v-model="model.introduction"
              label="Giới thiệu bản thân"
              hint="Kinh nghiệm, thế mạnh, công việc bạn làm tốt... (20–2000 ký tự)"
              rows="4"
              auto-grow
              counter="2000"
              :rules="[rules.required('Vui lòng nhập phần giới thiệu'), rules.minLength(20), rules.maxLength(2000)]"
              :error-messages="fieldErrors.introduction"
              class="mb-2"
            />
            <v-text-field
              v-model.number="model.experienceYears"
              label="Số năm kinh nghiệm"
              type="number"
              min="0"
              max="50"
              :rules="[experienceRule]"
              :error-messages="fieldErrors.experienceYears"
              class="mb-2"
            />
            <v-autocomplete
              v-model="model.districtIds"
              :items="districts"
              item-title="name"
              item-value="id"
              label="Khu vực làm việc"
              hint="Bạn chỉ thấy việc mới ở các khu vực đã chọn"
              persistent-hint
              multiple
              chips
              closable-chips
              :rules="[districtRule]"
              :error-messages="fieldErrors.districtIds"
              class="mb-4"
            />
            <div class="mb-6">
              <div class="font-weight-medium">Nơi xuất phát (tuỳ chọn)</div>
              <p class="text-body-2 text-medium-emphasis mb-2">
                Bấm vào bản đồ để ghim nơi bạn thường đi làm từ đó. Việc gần bạn sẽ hiện trước. Khách không thấy vị trí này.
              </p>
              <LocationPicker v-model="model.base" :focus="mapFocus" label="Bản đồ ghim nơi xuất phát" :error-messages="fieldErrors.baseLatitude" />
            </div>
            <v-textarea
              v-model="model.bankInfo"
              label="Tài khoản nhận tiền rút từ ví (tuỳ chọn)"
              hint="Ví dụ: Vietcombank 0123456789 - NGUYEN VAN A. Dùng để nhận tiền khi bạn rút từ ví."
              persistent-hint
              rows="2"
              auto-grow
              counter="500"
              :rules="[rules.maxLength(500)]"
              :error-messages="fieldErrors.bankInfo"
            />
            <v-btn type="submit" color="primary" class="mt-4" :loading="saving">Lưu</v-btn>
          </v-form>
        </v-card-text>
      </v-card>
    </v-col>

    <v-col cols="12" md="4" order="1" order-md="2">
      <v-card>
        <v-card-title class="d-flex align-center">
          Trạng thái
          <v-spacer />
          <v-chip :color="status.color" variant="tonal" size="small">{{ status.text }}</v-chip>
        </v-card-title>
        <v-card-text>
          <p class="mb-3">{{ statusHint }}</p>
          <v-alert
            v-if="profile.adminNote"
            :type="profile.approvalStatus === 'Suspended' ? 'warning' : 'error'"
            variant="tonal"
            density="compact"
            title="Lý do từ quản trị viên"
          >
            {{ profile.adminNote }}
          </v-alert>
          <div class="d-flex justify-space-between text-body-2 mt-4">
            <span class="text-medium-emphasis">Việc đã hoàn thành</span>
            <span class="font-weight-bold">{{ profile.completedCount }}</span>
          </div>
          <div class="d-flex justify-space-between text-body-2 mt-2">
            <span class="text-medium-emphasis">Đánh giá</span>
            <span class="font-weight-bold">{{ profile.reviewCount ? `${profile.avgRating.toFixed(1)} ★ (${profile.reviewCount})` : 'Chưa có' }}</span>
          </div>
        </v-card-text>
      </v-card>
    </v-col>
  </v-row>
</template>
