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

// Menu ben trai cua layout theo vai tro. Them muc moi o day khi lam cac lat S2..S7.
export const ROLE_MENUS = {
  Customer: [
    { title: 'Trang của tôi', icon: 'mdi-view-dashboard-outline', to: '/customer', exact: true },
    { title: 'Tìm dịch vụ', icon: 'mdi-magnify', to: '/services' },
    { title: 'Đơn của tôi', icon: 'mdi-clipboard-text-clock-outline', to: '/customer/bookings' },
    { title: 'Hồ sơ cá nhân', icon: 'mdi-account-circle-outline', to: '/customer/profile' },
  ],
  Worker: [
    { title: 'Tổng quan', icon: 'mdi-view-dashboard-outline', to: '/worker', exact: true },
    { title: 'Hồ sơ nhân viên', icon: 'mdi-card-account-details-outline', to: '/worker/work-profile' },
    { title: 'Hồ sơ cá nhân', icon: 'mdi-account-circle-outline', to: '/worker/profile' },
  ],
  Admin: [
    { title: 'Tổng quan', icon: 'mdi-view-dashboard-outline', to: '/admin', exact: true },
    { title: 'Danh mục', icon: 'mdi-shape-outline', to: '/admin/categories' },
    { title: 'Dịch vụ', icon: 'mdi-broom', to: '/admin/services' },
    { title: 'Nhân viên', icon: 'mdi-account-group-outline', to: '/admin/workers' },
    { title: 'Hồ sơ cá nhân', icon: 'mdi-account-circle-outline', to: '/admin/profile' },
  ],
}

// Chi cho phep chuyen huong ve duong dan noi bo (tranh open redirect qua ?redirect=)
export function safeRedirect(path) {
  return typeof path === 'string' && path.startsWith('/') && !path.startsWith('//') ? path : null
}
