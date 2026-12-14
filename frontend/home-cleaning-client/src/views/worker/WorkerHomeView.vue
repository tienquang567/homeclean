<script setup>
import { computed, onMounted } from 'vue'
import { useAuthStore } from '../../stores/auth'

const auth = useAuthStore()

// Trang thai duyet ho so nhan vien: Pending / Approved / Rejected / Suspended (D29, D33)
const STATUS_INFO = {
  Pending: {
    type: 'info',
    title: 'Hồ sơ đang chờ duyệt',
    text: 'Hãy hoàn thiện hồ sơ (giới thiệu + khu vực làm việc) để quản trị viên duyệt. Trong lúc chờ, bạn chưa thể nhận việc.',
  },
  Approved: {
    type: 'success',
    title: 'Hồ sơ đã được duyệt',
    text: 'Bạn có thể xem danh sách việc mới trong khu vực của mình và nhận việc (sẽ có ở các bước tiếp theo).',
  },
  Rejected: {
    type: 'error',
    title: 'Hồ sơ bị từ chối',
    text: 'Vui lòng cập nhật hồ sơ theo góp ý của quản trị viên rồi gửi lại.',
  },
  Suspended: {
    type: 'warning',
    title: 'Tài khoản nhân viên đang bị tạm ngưng',
    text: 'Bạn không thể nhận việc mới. Việc đã nhận vẫn giữ nguyên. Vui lòng liên hệ quản trị viên.',
  },
}

const info = computed(() => STATUS_INFO[auth.user?.workerApprovalStatus])

// Lay trang thai moi nhat (Admin co the vua duyet)
onMounted(() => auth.refreshMe().catch(() => {}))
</script>

<template>
  <h1 class="text-h5 mb-4">Xin chào, {{ auth.user?.fullName }}</h1>
  <v-alert v-if="info" :type="info.type" variant="tonal" :title="info.title" class="mb-4">
    {{ info.text }}
    <div class="mt-3">
      <v-btn :to="{ name: 'worker-work-profile' }" color="primary" variant="flat" size="small">Xem hồ sơ nhân viên</v-btn>
    </div>
  </v-alert>
</template>
