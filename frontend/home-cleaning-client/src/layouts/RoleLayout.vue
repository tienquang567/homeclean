<script setup>
import { computed, ref } from 'vue'
import { useRoute } from 'vue-router'
import { useDisplay } from 'vuetify'
import { useAuthStore } from '../stores/auth'
import { useLogout } from '../composables/useLogout'
import { APP_NAME } from '../utils/brand'
import { ROLE_LABELS, ROLE_MENUS } from '../utils/roles'
import UserMenu from '../components/common/UserMenu.vue'

// Layout dung chung cho nhan vien va Admin; menu lay theo vai tro (utils/roles.js)
const auth = useAuthStore()
const route = useRoute()
const { mobile } = useDisplay()
const logout = useLogout()
const drawer = ref(null) // null: Vuetify tu mo tren may tinh, dong tren dien thoai
const menu = computed(() => ROLE_MENUS[auth.role] ?? [])
// Trang chi tiet (vd /worker/my-jobs/5) van lam sang muc cha
const isActive = (item) => (item.exact ? route.path === item.to : route.path.startsWith(item.to))
</script>

<template>
  <!-- Menu dat truoc thanh tren de chiem het chieu cao -->
  <v-navigation-drawer v-model="drawer" :temporary="mobile" :permanent="!mobile" width="256" color="surface">
    <div class="d-flex align-center justify-space-between px-6 border-b" style="height: 64px">
      <router-link to="/" class="text-h6 text-ink text-decoration-none">{{ APP_NAME }}</router-link>
      <span class="text-caption font-weight-bold text-primary">{{ ROLE_LABELS[auth.role] }}</span>
    </div>
    <v-list nav class="pa-3">
      <v-list-item
        v-for="item in menu"
        :key="item.to"
        :to="item.to"
        :prepend-icon="item.icon"
        :title="item.title"
        :active="isActive(item)"
        color="primary"
        rounded="lg"
      />
    </v-list>
    <template #append>
      <v-list nav class="pa-3 border-t">
        <v-list-item to="/" exact :active="false" prepend-icon="mdi-arrow-left" title="Về trang chủ" rounded="lg" />
        <v-list-item prepend-icon="mdi-logout" title="Đăng xuất" base-color="error" rounded="lg" @click="logout" />
      </v-list>
    </template>
  </v-navigation-drawer>

  <v-app-bar color="surface" height="64" flat class="border-b">
    <v-app-bar-nav-icon v-if="mobile" aria-label="Mở menu" @click="drawer = !drawer" />
    <div class="text-body-2 text-truncate flex-grow-1" :class="mobile ? 'px-1' : 'px-6'">
      <span class="text-medium-emphasis d-none d-sm-inline">{{ ROLE_LABELS[auth.role] }}&nbsp; / &nbsp;</span>
      <span class="font-weight-bold">{{ route.meta.title }}</span>
    </div>
    <div class="pr-3 pr-md-8"><UserMenu /></div>
  </v-app-bar>

  <v-main>
    <v-container class="py-6 px-4 px-md-8" style="max-width: 1200px">
      <router-view />
    </v-container>
  </v-main>
</template>
