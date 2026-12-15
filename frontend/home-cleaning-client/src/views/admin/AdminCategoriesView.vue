<script setup>
import { onMounted, reactive, ref } from 'vue'
import FormDialog from '../../components/common/FormDialog.vue'
import { useNotifyStore } from '../../stores/notify'
import { createCategory, listCategories, updateCategory } from '../../services/adminCatalogApi'
import { getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { rules } from '../../utils/validators'
import { formatDateTime } from '../../utils/labels'

// Admin quan ly danh muc (CT-01, D37): khong xoa, chi bat/tat. Danh muc it nen khong phan trang.
const notify = useNotifyStore()

const headers = [
  { title: 'Tên danh mục', key: 'name' },
  { title: 'Mô tả', key: 'description', sortable: false },
  { title: 'Số dịch vụ', key: 'serviceCount', align: 'center' },
  { title: 'Đang bật', key: 'isActive', align: 'center' },
  { title: 'Ngày tạo', key: 'createdAt' },
  { title: '', key: 'actions', align: 'end', sortable: false },
]

const items = ref([])
const loading = ref(false)
const loadError = ref('')
const toggling = ref(null)

async function load() {
  loading.value = true
  loadError.value = ''
  try {
    items.value = await listCategories()
  } catch (e) {
    loadError.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

function replaceItem(updated) {
  const i = items.value.findIndex((c) => c.id === updated.id)
  if (i >= 0) items.value[i] = updated
  else items.value.push(updated)
}

// Bat/tat ngay tren bang
async function toggleActive(item, value) {
  toggling.value = item.id
  try {
    replaceItem(await updateCategory(item.id, { name: item.name, description: item.description, isActive: value }))
    notify.success(value ? 'Đã bật danh mục.' : 'Đã tắt danh mục. Các dịch vụ trong danh mục bị ẩn khỏi trang công khai.')
  } catch (e) {
    notify.error(getErrorMessage(e))
  } finally {
    toggling.value = null
  }
}

// ----- Them / sua -----
const dialogOpen = ref(false)
const editingId = ref(null)
const form = reactive({ name: '', description: '', isActive: true })
const saving = ref(false)
const saveError = ref('')
const fieldErrors = ref({})

function openDialog(item = null) {
  editingId.value = item?.id ?? null
  form.name = item?.name ?? ''
  form.description = item?.description ?? ''
  form.isActive = item?.isActive ?? true
  saveError.value = ''
  fieldErrors.value = {}
  dialogOpen.value = true
}

async function save() {
  saving.value = true
  saveError.value = ''
  fieldErrors.value = {}
  const payload = { name: form.name.trim(), description: form.description?.trim() || null, isActive: form.isActive }
  try {
    const saved = editingId.value ? await updateCategory(editingId.value, payload) : await createCategory(payload)
    replaceItem(saved)
    notify.success(editingId.value ? 'Đã lưu danh mục.' : 'Đã thêm danh mục.')
    dialogOpen.value = false
  } catch (e) {
    saveError.value = getErrorMessage(e)
    fieldErrors.value = getFieldErrors(e)
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="d-flex align-center flex-wrap ga-3 mb-5">
    <div>
      <h1 class="text-h5">Danh mục dịch vụ</h1>
      <p class="text-body-2 text-medium-emphasis mt-1 mb-0">Tắt danh mục thì mọi dịch vụ bên trong bị ẩn với khách.</p>
    </div>
    <v-spacer />
    <v-btn color="primary" prepend-icon="mdi-plus" @click="openDialog()">Thêm danh mục</v-btn>
  </div>

  <v-alert v-if="loadError" type="error" variant="tonal" density="compact" class="mb-4">{{ loadError }}</v-alert>

  <v-card class="pa-4">
    <v-data-table
      :headers="headers"
      :items="items"
      :loading="loading"
      :items-per-page="-1"
      :mobile="null"
      mobile-breakpoint="md"
      hide-default-footer
      no-data-text="Chưa có danh mục"
      loading-text="Đang tải..."
    >
      <template #[`item.name`]="{ item }">
        <span class="font-weight-medium">{{ item.name }}</span>
      </template>
      <template #[`item.description`]="{ item }">
        <span class="text-medium-emphasis">{{ item.description || '—' }}</span>
      </template>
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
      <template #[`item.createdAt`]="{ item }">{{ formatDateTime(item.createdAt) }}</template>
      <template #[`item.actions`]="{ item }">
        <v-btn size="small" variant="tonal" color="primary" @click="openDialog(item)">Sửa</v-btn>
      </template>
    </v-data-table>
  </v-card>

  <FormDialog
    v-model="dialogOpen"
    :title="editingId ? 'Sửa danh mục' : 'Thêm danh mục'"
    :loading="saving"
    :error="saveError"
    @submit="save"
  >
    <v-text-field
      v-model="form.name"
      label="Tên danh mục"
      autofocus
      counter="100"
      :rules="[rules.required('Vui lòng nhập tên danh mục'), rules.minLength(2), rules.maxLength(100)]"
      :error-messages="fieldErrors.name"
      class="mb-2"
    />
    <v-textarea
      v-model="form.description"
      label="Mô tả (không bắt buộc)"
      rows="3"
      auto-grow
      counter="500"
      :rules="[rules.maxLength(500)]"
      :error-messages="fieldErrors.description"
    />
    <v-switch v-model="form.isActive" label="Hiển thị trên trang công khai" color="success" inset hide-details />
  </FormDialog>
</template>
