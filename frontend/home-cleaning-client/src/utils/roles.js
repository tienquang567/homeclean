// Ten vai tro trung voi backend (enum UserRole) va trang chu cua tung vai tro.
export const ROLES = {
  Customer: 'Customer',
  Worker: 'Worker',
  Admin: 'Admin',
}

export const ROLE_LABELS = {
  Customer: 'Khách hàng',
  Worker: 'Nhân viên',
  Admin: 'Quản trị viên',
}

export const ROLE_HOME = {
  Customer: '/customer',
  Worker: '/worker',
  Admin: '/admin',
}

// Thanh tren cung (trang cong khai + trang cua khach, D54). also: duong dan khac cung lam sang muc nay.
const HEADER_ROLE_LINKS = {
  Customer: [
    { title: 'Đơn của tôi', to: '/customer/bookings' },
    { title: 'Trang của tôi', to: '/customer', exact: true },
  ],
  Worker: [{ title: 'Khu vực nhân viên', to: '/worker' }],
  Admin: [{ title: 'Quản trị', to: '/admin' }],
}

export function headerLinks(role) {
  return [
    { title: 'Trang chủ', to: '/', exact: true },
    { title: 'Dịch vụ', to: '/services', also: ['/customer/book/'] },
    ...(HEADER_ROLE_LINKS[role] ?? [{ title: 'Trở thành nhân viên', to: '/register?type=Worker', exact: true }]),
  ]
}

// Menu ben trai cua nhan vien va Admin
export const ROLE_MENUS = {
  Worker: [
    { title: 'Tổng quan', icon: 'mdi-view-dashboard-outline', to: '/worker', exact: true },
    { title: 'Việc mới', icon: 'mdi-briefcase-search-outline', to: '/worker/jobs' },
    { title: 'Việc của tôi', icon: 'mdi-calendar-check-outline', to: '/worker/my-jobs' },
    { title: 'Ví của tôi', icon: 'mdi-wallet-outline', to: '/worker/wallet' },
    { title: 'Đánh giá của tôi', icon: 'mdi-star-outline', to: '/worker/reviews' },
    { title: 'Hồ sơ nhân viên', icon: 'mdi-card-account-details-outline', to: '/worker/work-profile' },
    { title: 'Hồ sơ cá nhân', icon: 'mdi-account-circle-outline', to: '/worker/profile' },
  ],
  Admin: [
    { title: 'Tổng quan', icon: 'mdi-view-dashboard-outline', to: '/admin', exact: true },
    { title: 'Đơn đặt lịch', icon: 'mdi-clipboard-text-clock-outline', to: '/admin/bookings' },
    { title: 'Người dùng', icon: 'mdi-account-multiple-outline', to: '/admin/users' },
    { title: 'Danh mục', icon: 'mdi-shape-outline', to: '/admin/categories' },
    { title: 'Dịch vụ', icon: 'mdi-broom', to: '/admin/services' },
    { title: 'Nhân viên', icon: 'mdi-account-group-outline', to: '/admin/workers' },
    { title: 'Ví và hoa hồng', icon: 'mdi-wallet-outline', to: '/admin/wallet' },
    { title: 'Đánh giá', icon: 'mdi-star-outline', to: '/admin/reviews' },
    { title: 'Hồ sơ cá nhân', icon: 'mdi-account-circle-outline', to: '/admin/profile' },
  ],
}

// Chi cho phep chuyen huong ve duong dan noi bo (tranh open redirect qua ?redirect=)
export function safeRedirect(path) {
  return typeof path === 'string' && path.startsWith('/') && !path.startsWith('//') ? path : null
}
