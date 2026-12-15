<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import DataTable from '../../components/common/DataTable.vue'
import FormDialog from '../../components/common/FormDialog.vue'
import ServiceImage from '../../components/common/ServiceImage.vue'
import { useNotifyStore } from '../../stores/notify'
import {
  createService, listCategories, listServices, removeServiceImage, toServicePayload, updateService, uploadServiceImage,
} from '../../services/adminCatalogApi'
import { getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { rules } from '../../utils/validators'
import { PRICING_TYPES, PRICING_TYPE_OPTIONS, durationText, priceText, quantityText } from '../../utils/labels'

// Admin quan ly dich vu + don gia + 1 anh (SV-01, D37, D39). Khong xoa: tat bang IsActive.
const notify = useNotifyStore()

const headers = [
  { title: 'Ảnh', key: 'imageUrl', width: 88 },
  { title: 'Dịch vụ', key: 'name' },
  { title: 'Giá', key: 'price' },
  { title: 'Thời lượng', key: 'durationMinutes' },
  { title: 'Đang bán', key: 'isActive', align: 'center' },
  { title: '', key: 'actions', align: 'end' },
]
const STATUS_OPTIONS = [
  { value: null, title: 'Tất cả trạng thái' },
  { value: true, title: 'Đang bán' },
  { value: false, title: 'Đã tắt' },
]

// ----- Danh muc (cho bo loc + form) -----
const categories = ref([])
const categoryOptions = computed(() =>
  categories.value.map((c) => ({ value: c.id, title: c.isActive ? c.name : `${c.name} (đang tắt)` })))

// ----- Danh sach -----
const search = ref('')
const categoryFilter = ref(null)
const statusFilter = ref(null)
const page = ref(1)
const pageSize = ref(20)
const items = ref([])
const total = ref(0)
const loading = ref(false)
const listError = ref('')
const toggling = ref(null)

async function load() {
  loading.value = true
  listError.value = ''
  try {
    const result = await listServices({
      page: page.value, pageSize: pageSize.value, q: search.value, categoryId: categoryFilter.value, isActive: statusFilter.value,
    })
    items.value = result.items
    total.value = result.total
  } catch (e) {
    listError.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

function reloadFromFirstPage() {
  if (page.value !== 1) page.value = 1
  else load()
}
watch([categoryFilter, statusFilter], reloadFromFirstPage)
let searchTimer
watch(search, () => {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(reloadFromFirstPage, 400)
})
onBeforeUnmount(() => clearTimeout(searchTimer))

function replaceItem(updated) {
  const i = items.value.findIndex((s) => s.id === updated.id)
  if (i >= 0) items.value[i] = updated
}

async function toggleActive(item, value) {
  toggling.value = item.id
  try {
    replaceItem(await updateService(item.id, toServicePayload(item, { isActive: value })))
    notify.success(value ? 'Đã mở bán dịch vụ.' : 'Đã tắt dịch vụ. Khách không còn thấy và đặt được.')
  } catch (e) {
    notify.error(getErrorMessage(e))
  } finally {
    toggling.value = null
  }
}

// ----- Them / sua dich vu -----
const dialogOpen = ref(false)
const editingId = ref(null)
const form = reactive({
  name: '', description: '', categoryId: null, pricingType: 'PerHour',
  price: null, durationMinutes: 60, minQuantity: null, maxQuantity: null, isActive: true,
})
const saving = ref(false)
const saveError = ref('')
const fieldErrors = ref({})

const isFixed = computed(() => form.pricingType === 'Fixed')
const unit = computed(() => PRICING_TYPES[form.pricingType]?.unit ?? '')

function openDialog(item = null) {
  editingId.value = item?.id ?? null
  Object.assign(form, item
    ? toServicePayload(item)
    : { name: '', description: '', categoryId: categoryFilter.value, pricingType: 'PerHour', price: null, durationMinutes: 60, minQuantity: 2, maxQuantity: 8, isActive: true })
  saveError.value = ''
  fieldErrors.value = {}
  dialogOpen.value = true
}

const toNumber = (v) => (v === '' || v === null || v === undefined ? null : Number(v))

async function save() {
  saving.value = true
  saveError.value = ''
  fieldErrors.value = {}
  const payload = {
    name: form.name.trim(),
    description: form.description.trim(),
    categoryId: form.categoryId,
    pricingType: form.pricingType,
    price: toNumber(form.price),
    durationMinutes: toNumber(form.durationMinutes),
    // Tron goi: khong gui so luong (D37)
    minQuantity: isFixed.value ? null : toNumber(form.minQuantity),
    maxQuantity: isFixed.value ? null : toNumber(form.maxQuantity),
    isActive: form.isActive,
  }
  try {
    if (editingId.value) {
      replaceItem(await updateService(editingId.value, payload))
      notify.success('Đã lưu dịch vụ.')
      dialogOpen.value = false
    } else {
      const created = await createService(payload)
      notify.success('Đã thêm dịch vụ. Hãy thêm ảnh cho dịch vụ.')
      dialogOpen.value = false
      reloadFromFirstPage()
      openImage(created) // tao xong thi mo luon hop thoai anh
    }
  } catch (e) {
    saveError.value = getErrorMessage(e)
    fieldErrors.value = getFieldErrors(e)
  } finally {
    saving.value = false
  }
}

// Quy tac form trung voi backend (SaveServiceRequest)
const priceRule = (v) => {
  const n = toNumber(v)
  if (n === null || Number.isNaN(n)) return 'Vui lòng nhập giá'
  if (!Number.isInteger(n)) return 'Giá phải là số nguyên (đồng)'
  return (n >= 1000 && n <= 100000000) || 'Giá từ 1.000 đến 100.000.000 đ'
}
// Theo m²: so phut uoc tinh cho 1 m², duoc tu 1 phut (D55)
const minDuration = computed(() => (form.pricingType === 'PerSqm' ? 1 : 15))
const durationRule = (v) => {
  const n = toNumber(v)
  return (Number.isInteger(n) && n >= minDuration.value && n <= 1440) || `Thời lượng từ ${minDuration.value} đến 1440 phút`
}
const durationLabel = computed(() => {
  if (isFixed.value) return 'Thời lượng (phút)'
  return form.pricingType === 'PerSqm' ? 'Số phút ước tính cho 1 m²' : `Số phút cho mỗi ${unit.value}`
})
const durationHint = computed(() => {
  if (isFixed.value) return 'Tổng thời gian làm'
  if (form.pricingType === 'PerSqm') return 'Để ước tính giờ xong việc, không ảnh hưởng giá'
  return `Ví dụ: 1 ${unit.value} mất bao nhiêu phút`
})
const quantityRule = (v) => {
  const n = toNumber(v)
  if (n === null || Number.isNaN(n)) return 'Vui lòng nhập số lượng'
  return (n > 0 && n <= 1000) || 'Số lượng lớn hơn 0 và không quá 1000'
}
const maxRule = (v) => toNumber(v) >= toNumber(form.minQuantity) || 'Phải lớn hơn hoặc bằng số lượng tối thiểu'

// ----- Anh dich vu (D39) -----
const MAX_IMAGE_BYTES = 2 * 1024 * 1024
const imageOpen = ref(false)
const imageService = ref(null)
const imageFile = ref(null)
const imageBusy = ref(false)
const imageError = ref('')

function openImage(item) {
  imageService.value = item
  imageFile.value = null
  imageError.value = ''
  imageOpen.value = true
}

const pickedFile = computed(() => (Array.isArray(imageFile.value) ? imageFile.value[0] : imageFile.value) ?? null)
const imageRule = (v) => {
  const f = Array.isArray(v) ? v[0] : v
  if (!f) return true
  if (!['image/jpeg', 'image/png', 'image/webp'].includes(f.type)) return 'Chỉ nhận ảnh JPG, PNG hoặc WEBP'
  return f.size <= MAX_IMAGE_BYTES || 'Ảnh tối đa 2 MB'
}

async function uploadImage() {
  const file = pickedFile.value
  if (!file || imageRule(file) !== true) return
  imageBusy.value = true
  imageError.value = ''
  try {
    const updated = await uploadServiceImage(imageService.value.id, file)
    imageService.value = updated
    replaceItem(updated)
    imageFile.value = null
    notify.success('Đã cập nhật ảnh dịch vụ.')
  } catch (e) {
    imageError.value = getErrorMessage(e)
  } finally {
    imageBusy.value = false
  }
}

async function removeImage() {
  imageBusy.value = true
  imageError.value = ''
  try {
    const updated = await removeServiceImage(imageService.value.id)
    imageService.value = updated
    replaceItem(updated)
    notify.success('Đã gỡ ảnh.')
  } catch (e) {
    imageError.value = getErrorMessage(e)
  } finally {
    imageBusy.value = false
  }
}

onMounted(async () => {
  try {
    categories.value = await listCategories()
  } catch (e) {
    listError.value = getErrorMessage(e)
  }
})
</script>

<template>
  <div class="d-flex align-center flex-wrap ga-3 mb-5">
    <div>
      <h1 class="text-h5">Dịch vụ</h1>
      <p class="text-body-2 text-medium-emphasis mt-1 mb-0">Đơn giá niêm yết cho toàn hệ thống. Đổi giá không ảnh hưởng đơn đã đặt.</p>
    </div>
    <v-spacer />
    <v-btn color="primary" prepend-icon="mdi-plus" @click="openDialog()">Thêm dịch vụ</v-btn>
  </div>

  <v-card>
    <v-card-text>
      <div class="filters">
        <v-text-field
          v-model="search" prepend-inner-icon="mdi-magnify" label="Tìm theo tên dịch vụ"
          density="compact" clearable hide-details max-width="420" min-width="240"
        />
        <v-select
          v-model="categoryFilter" :items="[{ value: null, title: 'Tất cả danh mục' }, ...categoryOptions]"
          label="Danh mục" density="compact" hide-details max-width="280" min-width="200"
        />
        <v-select
          v-model="statusFilter" :items="STATUS_OPTIONS" label="Trạng thái"
          density="compact" hide-details max-width="220" min-width="180"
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
        no-data-text="Chưa có dịch vụ nào"
        @load="load"
      >
        <template #[`item.imageUrl`]="{ item }">
          <ServiceImage :src="item.imageUrl" :alt="item.name" width="56" height="42" rounded class="my-2" />
        </template>
        <template #[`item.name`]="{ item }">
          <div class="font-weight-medium">{{ item.name }}</div>
          <div class="text-caption text-medium-emphasis">
            {{ item.categoryName }}
            <v-chip v-if="!item.categoryIsActive" size="x-small" color="warning" variant="tonal" class="ml-1">Danh mục đang tắt</v-chip>
          </div>
        </template>
        <template #[`item.price`]="{ item }">
          <div>{{ priceText(item) }}</div>
          <div class="text-caption text-medium-emphasis">{{ quantityText(item) || PRICING_TYPES[item.pricingType]?.text }}</div>
        </template>
        <template #[`item.durationMinutes`]="{ item }">{{ durationText(item) }}</template>
        <template #[`item.isActive`]="{ item }">
          <div class="d-flex justify-center">
            <v-switch
              :model-value="item.isActive"
              color="success"
              density="compact"
              hide-details
              inset
              :loading="toggling === item.id"
              :disabled="toggling === item.id"
              :aria-label="`Bật/tắt ${item.name}`"
              @update:model-value="(v) => toggleActive(item, v)"
            />
          </div>
        </template>
        <template #[`item.actions`]="{ item }">
          <div class="d-flex justify-end ga-2">
            <v-btn size="small" variant="tonal" prepend-icon="mdi-image-outline" @click="openImage(item)">Ảnh</v-btn>
            <v-btn size="small" variant="tonal" color="primary" @click="openDialog(item)">Sửa</v-btn>
          </div>
        </template>
      </DataTable>
    </v-card-text>
  </v-card>

  <!-- Them / sua dich vu -->
  <FormDialog
    v-model="dialogOpen"
    :title="editingId ? 'Sửa dịch vụ' : 'Thêm dịch vụ'"
    :loading="saving"
    :error="saveError"
    max-width="720"
    @submit="save"
  >
    <v-row dense>
      <v-col cols="12" md="7">
        <v-text-field
          v-model="form.name"
          label="Tên dịch vụ"
          counter="150"
          :rules="[rules.required('Vui lòng nhập tên dịch vụ'), rules.minLength(3), rules.maxLength(150)]"
          :error-messages="fieldErrors.name"
        />
      </v-col>
      <v-col cols="12" md="5">
        <v-select
          v-model="form.categoryId"
          :items="categoryOptions"
          label="Danh mục"
          :rules="[(v) => !!v || 'Vui lòng chọn danh mục']"
          :error-messages="fieldErrors.categoryId"
        />
      </v-col>
      <v-col cols="12">
        <v-textarea
          v-model="form.description"
          label="Mô tả (khách sẽ đọc)"
          rows="3"
          auto-grow
          counter="4000"
          :rules="[rules.required('Vui lòng nhập mô tả'), rules.minLength(10), rules.maxLength(4000)]"
          :error-messages="fieldErrors.description"
        />
      </v-col>
      <v-col cols="12" md="4">
        <v-select
          v-model="form.pricingType"
          :items="PRICING_TYPE_OPTIONS"
          label="Cách tính giá"
          :error-messages="fieldErrors.pricingType"
        />
      </v-col>
      <v-col cols="12" md="4">
        <v-text-field
          v-model="form.price"
          :label="`Giá (đ / ${unit})`"
          type="number"
          min="1000"
          step="1000"
          :rules="[priceRule]"
          :error-messages="fieldErrors.price"
        />
      </v-col>
      <v-col cols="12" md="4">
        <v-text-field
          :key="form.pricingType"
          v-model="form.durationMinutes"
          :label="durationLabel"
          type="number"
          :min="minDuration"
          max="1440"
          :hint="durationHint"
          persistent-hint
          :rules="[durationRule]"
          :error-messages="fieldErrors.durationMinutes"
        />
      </v-col>
      <template v-if="!isFixed">
        <v-col cols="6">
          <v-text-field
            v-model="form.minQuantity"
            :label="`Đặt tối thiểu (${unit})`"
            type="number"
            min="0"
            :rules="[quantityRule]"
            :error-messages="fieldErrors.minQuantity"
          />
        </v-col>
        <v-col cols="6">
          <v-text-field
            v-model="form.maxQuantity"
            :label="`Đặt tối đa (${unit})`"
            type="number"
            min="0"
            :rules="[quantityRule, maxRule]"
            :error-messages="fieldErrors.maxQuantity"
          />
        </v-col>
      </template>
      <v-col cols="12">
        <v-switch v-model="form.isActive" label="Đang bán (khách thấy và đặt được)" color="success" inset hide-details />
        <p v-if="editingId" class="text-caption text-medium-emphasis mt-1">
          Đổi giá chỉ áp dụng cho đơn đặt sau này; đơn đã đặt giữ giá cũ.
        </p>
      </v-col>
    </v-row>
  </FormDialog>

  <!-- Anh dich vu -->
  <v-dialog v-model="imageOpen" max-width="520" :persistent="imageBusy">
    <v-card v-if="imageService">
      <v-card-title class="text-wrap">Ảnh dịch vụ — {{ imageService.name }}</v-card-title>
      <v-card-text>
        <v-alert v-if="imageError" type="error" variant="tonal" density="compact" class="mb-4">{{ imageError }}</v-alert>
        <ServiceImage :src="imageService.imageUrl" :alt="imageService.name" height="240" rounded class="mb-4" />
        <v-file-input
          v-model="imageFile"
          label="Chọn ảnh mới (JPG, PNG, WEBP, tối đa 2 MB)"
          accept="image/jpeg,image/png,image/webp"
          prepend-icon="mdi-camera"
          show-size
          :rules="[imageRule]"
          :disabled="imageBusy"
        />
      </v-card-text>
      <v-card-actions>
        <v-btn v-if="imageService.imageUrl" color="error" variant="text" :disabled="imageBusy" @click="removeImage">Gỡ ảnh</v-btn>
        <v-spacer />
        <v-btn variant="text" :disabled="imageBusy" @click="imageOpen = false">Đóng</v-btn>
        <v-btn
          color="primary"
          variant="flat"
          :loading="imageBusy"
          :disabled="!pickedFile || imageRule(pickedFile) !== true"
          @click="uploadImage"
        >
          Tải lên
        </v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>
