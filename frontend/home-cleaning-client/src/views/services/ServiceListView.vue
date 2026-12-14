<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import ServiceCard from '../../components/common/ServiceCard.vue'
import { getCategories, getServices } from '../../services/catalogApi'
import { getErrorMessage } from '../../utils/apiError'

// Danh sach dich vu cong khai (SV-05, D38). Bo loc nam tren URL (?q=&categoryId=&page=) de chia se link / bam Back duoc.
const PAGE_SIZE = 12
const route = useRoute()
const router = useRouter()

const categories = ref([])
const items = ref([])
const total = ref(0)
const loading = ref(false)
const error = ref('')

const q = computed(() => (typeof route.query.q === 'string' ? route.query.q : ''))
const categoryId = computed(() => Number(route.query.categoryId) || null)
const page = computed(() => Math.max(1, Number(route.query.page) || 1))
const pageCount = computed(() => Math.max(1, Math.ceil(total.value / PAGE_SIZE)))

const searchText = ref(q.value)
watch(q, (v) => { searchText.value = v })

// Doi bo loc -> ve trang 1
function setQuery(patch) {
  const next = { q: q.value || undefined, categoryId: categoryId.value || undefined, page: undefined, ...patch }
  for (const k of Object.keys(next)) if (next[k] === null || next[k] === '' || next[k] === 1) next[k] = undefined
  router.push({ name: 'services', query: next })
}

async function load() {
  loading.value = true
  error.value = ''
  try {
    const result = await getServices({ page: page.value, pageSize: PAGE_SIZE, q: q.value, categoryId: categoryId.value })
    items.value = result.items
    total.value = result.total
  } catch (e) {
    error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}

// Chi tai lai khi van o trang danh sach (luc chuyen sang trang chi tiet, route doi truoc khi trang nay dong)
watch(() => route.query, () => { if (route.name === 'services') load() }, { immediate: true })

onMounted(async () => {
  try {
    categories.value = await getCategories()
  } catch {
    // Khong co danh muc thi van tim theo tu khoa duoc
  }
})

const title = computed(() => categories.value.find((c) => c.id === categoryId.value)?.name ?? 'Tất cả dịch vụ')
</script>

<template>
  <v-container class="py-8" style="max-width: 1200px">
    <h1 class="text-h4 mb-1">{{ title }}</h1>
    <p class="text-medium-emphasis mb-6">Giá niêm yết rõ ràng. Đặt lịch xong, nhân viên trong khu vực của bạn sẽ nhận việc.</p>

    <v-form class="mb-4" @submit.prevent="setQuery({ q: searchText?.trim() })">
      <v-text-field
        v-model="searchText"
        prepend-inner-icon="mdi-magnify"
        label="Tìm dịch vụ (ví dụ: dọn nhà, máy lạnh, sofa...)"
        variant="outlined"
        density="comfortable"
        clearable
        hide-details
        @click:clear="setQuery({ q: null })"
      >
        <template #append-inner>
          <v-btn type="submit" color="primary" variant="flat" size="small">Tìm</v-btn>
        </template>
      </v-text-field>
    </v-form>

    <v-chip-group
      :model-value="categoryId"
      selected-class="text-primary"
      column
      class="mb-4"
      @update:model-value="(v) => setQuery({ categoryId: v ?? null })"
    >
      <v-chip :value="null" filter variant="outlined">Tất cả</v-chip>
      <v-chip v-for="c in categories" :key="c.id" :value="c.id" filter variant="outlined">{{ c.name }}</v-chip>
    </v-chip-group>

    <v-alert v-if="error" type="error" variant="tonal" class="mb-4">
      {{ error }}
      <template #append><v-btn variant="text" @click="load">Thử lại</v-btn></template>
    </v-alert>

    <v-progress-linear v-if="loading" indeterminate color="primary" class="mb-4" />

    <template v-if="!loading && !error">
      <p class="text-body-2 text-medium-emphasis mb-3">
        {{ total ? `Tìm thấy ${total} dịch vụ` : '' }}{{ q ? ` cho “${q}”` : '' }}
      </p>

      <v-row v-if="items.length">
        <v-col v-for="s in items" :key="s.id" cols="12" sm="6" md="4" lg="3">
          <ServiceCard :service="s" />
        </v-col>
      </v-row>

      <v-sheet v-else class="text-center py-12" color="grey-lighten-4" rounded>
        <v-icon icon="mdi-magnify-close" size="48" color="grey" />
        <p class="mt-3 mb-4">Không tìm thấy dịch vụ phù hợp.</p>
        <v-btn variant="tonal" color="primary" @click="router.push({ name: 'services' })">Xem tất cả dịch vụ</v-btn>
      </v-sheet>

      <v-pagination
        v-if="pageCount > 1"
        :model-value="page"
        :length="pageCount"
        class="mt-6"
        @update:model-value="(p) => setQuery({ page: p })"
      />
    </template>
  </v-container>
</template>
