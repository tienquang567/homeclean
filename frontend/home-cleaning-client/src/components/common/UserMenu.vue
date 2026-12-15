<script setup>
import { useAuthStore } from '../../stores/auth'
import { useLogout } from '../../composables/useLogout'
import { ROLE_HOME, ROLE_LABELS } from '../../utils/roles'

const auth = useAuthStore()
const logout = useLogout()
</script>

<template>
  <v-menu location="bottom end">
    <template #activator="{ props }">
      <v-btn v-bind="props" variant="outlined" color="secondary" aria-label="Tài khoản" class="user-btn">
        <v-icon icon="mdi-account-circle-outline" />
        <span class="d-none d-sm-inline ml-2">{{ auth.user?.fullName }}</span>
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

<style scoped>
/* Dien thoai chi con bieu tuong -> nut vuong */
@media (max-width: 599px) {
  .user-btn {
    min-width: 40px;
    padding: 0;
  }
}
</style>
