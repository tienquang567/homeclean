<script setup>
import { useRouter } from 'vue-router'
import { useAuthStore } from '../../stores/auth'
import { useNotifyStore } from '../../stores/notify'
import { ROLE_HOME, ROLE_LABELS } from '../../utils/roles'

const auth = useAuthStore()
const notify = useNotifyStore()
const router = useRouter()

function logout() {
  auth.logout()
  notify.info('Bạn đã đăng xuất.')
  router.push({ name: 'login' })
}
</script>

<template>
  <v-menu location="bottom end">
    <template #activator="{ props }">
      <v-btn v-bind="props" variant="text" prepend-icon="mdi-account-circle" class="text-none">
        <span class="d-none d-sm-inline">{{ auth.user?.fullName }}</span>
      </v-btn>
    </template>
    <v-list density="compact" min-width="220">
      <v-list-item :title="auth.user?.fullName" :subtitle="ROLE_LABELS[auth.role]" />
      <v-divider />
      <v-list-item prepend-icon="mdi-view-dashboard-outline" title="Trang của tôi" :to="ROLE_HOME[auth.role]" />
      <v-list-item prepend-icon="mdi-account-edit-outline" title="Hồ sơ cá nhân" :to="`${ROLE_HOME[auth.role]}/profile`" />
      <v-list-item prepend-icon="mdi-logout" title="Đăng xuất" @click="logout" />
    </v-list>
  </v-menu>
</template>
