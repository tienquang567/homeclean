import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import { pageTitle } from '../utils/brand'
import PublicLayout from '../layouts/PublicLayout.vue'
import AuthLayout from '../layouts/AuthLayout.vue'
import CustomerLayout from '../layouts/CustomerLayout.vue'
import RoleLayout from '../layouts/RoleLayout.vue'

const ProfileView = () => import('../views/common/ProfileView.vue')

// meta: requiresAuth (phai dang nhap), roles (vai tro duoc vao), guestOnly (chi khi chua dang nhap), title (tieu de tab).
// meta cua route cha duoc gop xuong route con.
const routes = [
  {
    path: '/',
    component: PublicLayout,
    children: [
      { path: '', name: 'home', component: () => import('../views/HomeView.vue') },
      { path: 'services', name: 'services', component: () => import('../views/services/ServiceListView.vue'), meta: { title: 'Dịch vụ' } },
      { path: 'services/:id(\\d+)', name: 'service-detail', component: () => import('../views/services/ServiceDetailView.vue'), meta: { title: 'Chi tiết dịch vụ' } },
      // Trang tam Giai doan 1: kiem tra Frontend goi duoc Backend
      { path: 'system-check', name: 'system-check', component: () => import('../views/SystemCheckView.vue'), meta: { title: 'Kiểm tra hệ thống' } },
    ],
  },
  {
    path: '/',
    component: AuthLayout,
    children: [
      { path: 'login', name: 'login', component: () => import('../views/auth/LoginView.vue'), meta: { guestOnly: true, title: 'Đăng nhập' } },
      { path: 'register', name: 'register', component: () => import('../views/auth/RegisterView.vue'), meta: { guestOnly: true, title: 'Đăng ký' } },
    ],
  },
  {
    path: '/customer',
    component: CustomerLayout,
    meta: { requiresAuth: true, roles: ['Customer'] },
    children: [
      { path: '', name: 'customer-home', component: () => import('../views/customer/CustomerHomeView.vue'), meta: { title: 'Trang của tôi' } },
      { path: 'book/:serviceId(\\d+)', name: 'customer-book', component: () => import('../views/customer/BookingCreateView.vue'), meta: { title: 'Đặt lịch' } },
      { path: 'bookings', name: 'customer-bookings', component: () => import('../views/customer/MyBookingsView.vue'), meta: { title: 'Đơn của tôi' } },
      { path: 'bookings/:id(\\d+)', name: 'customer-booking-detail', component: () => import('../views/customer/BookingDetailView.vue'), meta: { title: 'Chi tiết đơn' } },
      { path: 'profile', name: 'customer-profile', component: ProfileView, meta: { title: 'Hồ sơ cá nhân' } },
    ],
  },
  {
    path: '/worker',
    component: RoleLayout,
    meta: { requiresAuth: true, roles: ['Worker'] },
    children: [
      { path: '', name: 'worker-home', component: () => import('../views/worker/WorkerHomeView.vue'), meta: { title: 'Tổng quan' } },
      { path: 'jobs', name: 'worker-jobs', component: () => import('../views/worker/JobBoardView.vue'), meta: { title: 'Việc mới' } },
      { path: 'my-jobs', name: 'worker-my-jobs', component: () => import('../views/worker/MyJobsView.vue'), meta: { title: 'Việc của tôi' } },
      { path: 'my-jobs/:id(\\d+)', name: 'worker-my-job-detail', component: () => import('../views/worker/MyJobDetailView.vue'), meta: { title: 'Chi tiết việc' } },
      { path: 'wallet', name: 'worker-wallet', component: () => import('../views/worker/WorkerWalletView.vue'), meta: { title: 'Ví của tôi' } },
      { path: 'reviews', name: 'worker-reviews', component: () => import('../views/worker/WorkerReviewsView.vue'), meta: { title: 'Đánh giá của tôi' } },
      { path: 'work-profile', name: 'worker-work-profile', component: () => import('../views/worker/WorkerProfileView.vue'), meta: { title: 'Hồ sơ nhân viên' } },
      { path: 'profile', name: 'worker-profile', component: ProfileView, meta: { title: 'Hồ sơ cá nhân' } },
    ],
  },
  {
    path: '/admin',
    component: RoleLayout,
    meta: { requiresAuth: true, roles: ['Admin'] },
    children: [
      { path: '', name: 'admin-home', component: () => import('../views/admin/AdminHomeView.vue'), meta: { title: 'Tổng quan' } },
      { path: 'categories', name: 'admin-categories', component: () => import('../views/admin/AdminCategoriesView.vue'), meta: { title: 'Danh mục' } },
      { path: 'services', name: 'admin-services', component: () => import('../views/admin/AdminServicesView.vue'), meta: { title: 'Dịch vụ' } },
      { path: 'workers', name: 'admin-workers', component: () => import('../views/admin/AdminWorkersView.vue'), meta: { title: 'Nhân viên' } },
      { path: 'bookings', name: 'admin-bookings', component: () => import('../views/admin/AdminBookingsView.vue'), meta: { title: 'Đơn đặt lịch' } },
      { path: 'bookings/:id(\\d+)', name: 'admin-booking-detail', component: () => import('../views/admin/AdminBookingDetailView.vue'), meta: { title: 'Chi tiết đơn' } },
      { path: 'users', name: 'admin-users', component: () => import('../views/admin/AdminUsersView.vue'), meta: { title: 'Người dùng' } },
      { path: 'wallet', name: 'admin-wallet', component: () => import('../views/admin/AdminWalletView.vue'), meta: { title: 'Ví và hoa hồng' } },
      { path: 'reviews', name: 'admin-reviews', component: () => import('../views/admin/AdminReviewsView.vue'), meta: { title: 'Đánh giá' } },
      { path: 'profile', name: 'admin-profile', component: ProfileView, meta: { title: 'Hồ sơ cá nhân' } },
    ],
  },
  {
    path: '/:pathMatch(.*)*',
    component: PublicLayout,
    children: [{ path: '', name: 'not-found', component: () => import('../views/NotFoundView.vue'), meta: { title: 'Không tìm thấy' } }],
  },
]

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => ({ top: 0 }),
})

// Router guard chi bao ve giao dien. Quyen that su do backend kiem tra ([Authorize] -> 401/403).
router.beforeEach(async (to) => {
  const auth = useAuthStore()
  await auth.init()

  if (to.meta.requiresAuth && !auth.isAuthenticated) {
    return { name: 'login', query: { redirect: to.fullPath } }
  }
  if (to.meta.roles && !to.meta.roles.includes(auth.role)) {
    return auth.homeRoute // sai vai tro -> ve trang cua vai tro minh
  }
  if (to.meta.guestOnly && auth.isAuthenticated) {
    return auth.homeRoute
  }
  return true
})

router.afterEach((to) => {
  document.title = pageTitle(to.meta.title)
})

export default router
