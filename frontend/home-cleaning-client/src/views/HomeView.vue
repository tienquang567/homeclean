<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import ServiceCard from '../components/common/ServiceCard.vue'
import { useAuthStore } from '../stores/auth'
import { getCategories, getDistricts, getServices } from '../services/catalogApi'
import { heroImage } from '../utils/serviceImages'

// Trang chu cong khai: dat nhanh (dich vu + khu vuc), dich vu noi bat, cach hoat dong
const auth = useAuthStore()
const router = useRouter()

const categories = ref([])
const services = ref([])
const districts = ref([])
const loading = ref(true)
const serviceId = ref(null)
const districtId = ref(null)

// Nhan vien / Admin khong dat lich duoc -> khong hien thanh dat nhanh
const canBook = computed(() => !auth.isAuthenticated || auth.role === 'Customer')

const benefits = [
  { title: 'Đặt lịch nhanh', text: 'Chọn dịch vụ, thời gian và địa chỉ tại 12 quận nội thành Hà Nội rồi gửi đơn.' },
  { title: 'Giá niêm yết rõ ràng', text: 'Giá tính theo giờ, theo m² hoặc trọn gói. Bạn biết tổng tiền trước khi đặt.' },
  { title: 'Nhân viên đã được duyệt', text: 'Chỉ nhân viên được quản trị viên duyệt hồ sơ mới thấy và nhận được đơn.' },
  { title: 'Bảo vệ thông tin của bạn', text: 'Số điện thoại và địa chỉ chi tiết chỉ hiện với nhân viên đã nhận đơn.' },
]
const steps = [
  { title: 'Chọn dịch vụ và khung giờ', text: 'Chọn số giờ hoặc diện tích, giờ làm trong khoảng 06:00–21:00 và địa chỉ. Hệ thống tính tiền ngay.' },
  { title: 'Nhân viên trong khu vực nhận việc', text: 'Đơn hiện trong danh sách việc mới của nhân viên ở quận bạn chọn. Ai nhận trước sẽ làm.' },
  { title: 'Theo dõi và đánh giá', text: 'Xem tên, số điện thoại nhân viên và trạng thái ở mục Đơn của tôi. Xong việc, bạn đánh giá nhân viên.' },
]

// Chua dang nhap -> router dua qua trang dang nhap roi quay lai dung trang dat lich
function book() {
  if (!serviceId.value) return router.push({ name: 'services' })
  router.push({
    name: 'customer-book',
    params: { serviceId: serviceId.value },
    query: districtId.value ? { districtId: districtId.value } : {},
  })
}

onMounted(async () => {
  // Moi phan tai rieng: mot API loi thi phan con lai van hien
  const [cats, page, dists] = await Promise.allSettled([getCategories(), getServices({ pageSize: 50 }), getDistricts()])
  if (cats.status === 'fulfilled') categories.value = cats.value
  if (page.status === 'fulfilled') services.value = page.value.items
  if (dists.status === 'fulfilled') districts.value = dists.value
  loading.value = false
})
</script>

<template>
  <section class="bg-surface border-b">
    <v-container class="wrap py-10 py-md-14">
      <v-row class="ga-0" align="stretch">
        <v-col cols="12" md="6" class="d-flex flex-column justify-center pr-md-8">
          <div class="text-body-2 font-weight-bold text-primary mb-3">12 quận nội thành Hà Nội</div>
          <h1 class="hero-title">Đặt lịch dọn dẹp tại nhà, nhân viên gần bạn nhận việc</h1>
          <p class="text-body-1 text-medium-emphasis mt-5 hero-text">
            Không cần tìm và so sánh từng người. Bạn chọn dịch vụ, khung giờ và khu vực, nhân viên đã được duyệt sẽ nhận đơn.
          </p>

          <v-form v-if="canBook" class="quick mt-7" @submit.prevent="book">
            <v-autocomplete
              v-model="serviceId"
              :items="services"
              item-title="name"
              item-value="id"
              label="Dịch vụ"
              bg-color="surface"
              hide-details
            />
            <v-autocomplete
              v-model="districtId"
              :items="districts"
              item-title="name"
              item-value="id"
              label="Quận"
              bg-color="surface"
              hide-details
            />
            <v-btn type="submit" color="primary" variant="flat" height="48">Đặt lịch</v-btn>
          </v-form>
          <div v-else class="mt-7">
            <v-btn color="primary" variant="flat" size="large" :to="auth.homeRoute">Vào trang của tôi</v-btn>
          </div>

          <div v-if="categories.length" class="d-flex flex-wrap ga-4 row-gap-2 mt-5 text-body-2">
            <span class="text-medium-emphasis">Phổ biến:</span>
            <router-link
              v-for="c in categories.slice(0, 4)"
              :key="c.id"
              :to="{ name: 'services', query: { categoryId: c.id } }"
              class="quick-link"
            >
              {{ c.name }}
            </router-link>
          </div>
        </v-col>
        <v-col cols="12" md="6">
          <v-img :src="heroImage" alt="Phòng khách sáng sủa, gọn gàng sau khi dọn dẹp" cover class="hero-image" />
        </v-col>
      </v-row>

      <v-row class="mt-8 pt-6 border-t">
        <v-col v-for="(b, i) in benefits" :key="b.title" cols="12" sm="6" lg="3">
          <div class="text-body-2 font-weight-bold">0{{ i + 1 }}. {{ b.title }}</div>
          <p class="text-body-2 text-medium-emphasis mt-1">{{ b.text }}</p>
        </v-col>
      </v-row>
    </v-container>
  </section>

  <section>
    <v-container class="wrap py-12">
      <div class="d-flex flex-wrap align-end justify-space-between ga-3 mb-6">
        <div>
          <h2 class="text-h5">Dịch vụ của chúng tôi</h2>
          <p class="text-body-2 text-medium-emphasis mt-1">Chọn một dịch vụ để xem chi tiết và đặt lịch.</p>
        </div>
        <v-btn variant="text" color="primary" append-icon="mdi-arrow-right" :to="{ name: 'services' }">Xem tất cả</v-btn>
      </div>
      <v-row v-if="loading">
        <v-col v-for="n in 3" :key="n" cols="12" sm="6" md="4"><v-skeleton-loader type="image, article" /></v-col>
      </v-row>
      <v-row v-else-if="services.length">
        <v-col v-for="s in services.slice(0, 6)" :key="s.id" cols="12" sm="6" md="4">
          <ServiceCard :service="s" />
        </v-col>
      </v-row>
      <p v-else class="text-medium-emphasis">Chưa có dịch vụ nào đang mở bán.</p>
    </v-container>
  </section>

  <section class="bg-surface border-t">
    <v-container class="wrap py-12">
      <h2 class="text-h5">Đặt dịch vụ trong 3 bước</h2>
      <v-row class="mt-4">
        <v-col v-for="(s, i) in steps" :key="s.title" cols="12" md="4">
          <div class="border-t pt-5">
            <div class="text-caption font-weight-bold text-primary">Bước {{ i + 1 }}</div>
            <h3 class="text-subtitle-1 font-weight-bold mt-1">{{ s.title }}</h3>
            <p class="text-body-2 text-medium-emphasis mt-1">{{ s.text }}</p>
          </div>
        </v-col>
      </v-row>
    </v-container>
  </section>
</template>

<style scoped>
.wrap {
  max-width: 1280px;
}
.hero-title {
  font-size: clamp(1.875rem, 4vw, 3rem);
  line-height: 1.15;
  font-weight: 700;
  letter-spacing: -0.025em;
  text-wrap: balance;
}
.hero-text {
  max-width: 34rem;
}
.hero-image {
  height: 100%;
  min-height: 280px;
  border-radius: 16px;
}
.quick {
  display: grid;
  grid-template-columns: 1fr;
  gap: 8px;
  padding: 8px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  background: #f8fafc;
}
@media (min-width: 600px) {
  .quick {
    grid-template-columns: 5fr 4fr auto;
  }
}
@media (min-width: 960px) {
  .hero-image {
    min-height: 440px;
  }
}
.quick-link {
  color: #334155;
  font-weight: 500;
  text-underline-offset: 4px;
  text-decoration-color: #cbd5e1;
}
.quick-link:hover {
  color: rgb(var(--v-theme-primary));
}
</style>
