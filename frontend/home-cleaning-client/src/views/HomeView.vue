<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import ServiceCard from '../components/common/ServiceCard.vue'
import { useAuthStore } from '../stores/auth'
import { getCategories, getServices } from '../services/catalogApi'

// Trang chu cong khai: tim kiem, danh muc, mot so dich vu
const auth = useAuthStore()
const router = useRouter()

const searchText = ref('')
const categories = ref([])
const services = ref([])
const loading = ref(true)

const CATEGORY_ICONS = ['mdi-broom', 'mdi-home-city-outline', 'mdi-air-conditioner', 'mdi-sofa-outline', 'mdi-hammer-wrench']
const iconFor = (index) => CATEGORY_ICONS[index % CATEGORY_ICONS.length]

function search() {
  router.push({ name: 'services', query: searchText.value?.trim() ? { q: searchText.value.trim() } : {} })
}

onMounted(async () => {
  try {
    const [cats, page] = await Promise.all([getCategories(), getServices({ pageSize: 8 })])
    categories.value = cats
    services.value = page.items
  } catch {
    // Trang chu van hien phan gioi thieu neu API loi
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <v-sheet color="primary" class="py-12">
    <v-container class="text-center" style="max-width: 760px">
      <h1 class="text-h4 text-white mb-3">Dịch vụ dọn dẹp tại nhà – Hà Nội</h1>
      <p class="text-body-1 text-white mb-6" style="opacity: 0.9">
        Chọn dịch vụ, chọn giờ – nhân viên trong khu vực của bạn sẽ nhận việc. Giá rõ ràng do nền tảng niêm yết.
      </p>
      <v-form @submit.prevent="search">
        <v-text-field
          v-model="searchText"
          bg-color="white"
          variant="solo"
          prepend-inner-icon="mdi-magnify"
          placeholder="Bạn cần dọn dẹp gì? (dọn nhà, máy lạnh, sofa...)"
          hide-details
          rounded
        >
          <template #append-inner>
            <v-btn type="submit" color="primary" variant="flat" rounded>Tìm</v-btn>
          </template>
        </v-text-field>
      </v-form>
      <div v-if="!auth.isAuthenticated" class="d-flex justify-center ga-3 flex-wrap mt-6">
        <v-btn color="white" variant="flat" :to="{ name: 'register' }">Đăng ký đặt dịch vụ</v-btn>
        <v-btn color="white" variant="outlined" :to="{ name: 'register', query: { type: 'Worker' } }">Trở thành nhân viên</v-btn>
      </div>
      <v-btn v-else color="white" variant="flat" class="mt-6" :to="auth.homeRoute">Vào trang của tôi</v-btn>
    </v-container>
  </v-sheet>

  <v-container class="py-8" style="max-width: 1200px">
    <h2 class="text-h5 mb-4">Danh mục</h2>
    <v-row v-if="categories.length" class="mb-6">
      <v-col v-for="(c, i) in categories" :key="c.id" cols="6" sm="4" md="">
        <v-card :to="{ name: 'services', query: { categoryId: c.id } }" class="text-center pa-4 h-100" variant="tonal" color="primary">
          <v-icon :icon="iconFor(i)" size="36" class="mb-2" />
          <div class="text-body-2 font-weight-medium">{{ c.name }}</div>
        </v-card>
      </v-col>
    </v-row>
    <v-skeleton-loader v-else-if="loading" type="image" height="100" class="mb-6" />

    <div class="d-flex align-center mb-4">
      <h2 class="text-h5">Dịch vụ</h2>
      <v-spacer />
      <v-btn variant="text" color="primary" append-icon="mdi-arrow-right" :to="{ name: 'services' }">Xem tất cả</v-btn>
    </div>
    <v-progress-linear v-if="loading" indeterminate color="primary" />
    <v-row v-else-if="services.length">
      <v-col v-for="s in services" :key="s.id" cols="12" sm="6" md="4" lg="3">
        <ServiceCard :service="s" />
      </v-col>
    </v-row>
    <p v-else class="text-medium-emphasis">Chưa có dịch vụ nào đang mở bán.</p>
  </v-container>
</template>
