<script setup>
import { computed, ref } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '../../stores/auth'
import { APP_NAME } from '../../utils/brand'
import { headerLinks } from '../../utils/roles'
import UserMenu from './UserMenu.vue'

// Thanh tren cung cho trang cong khai va trang cua khach (D54)
const auth = useAuthStore()
const route = useRoute()
const drawer = ref(false)

const links = computed(() =>
  headerLinks(auth.role).map((l) => ({
    ...l,
    active: l.exact ? route.path === l.to : [l.to, ...(l.also ?? [])].some((p) => route.path.startsWith(p)),
  })),
)
</script>

<template>
  <v-app-bar color="surface" height="64" flat class="border-b">
    <div class="header-inner">
      <router-link to="/" class="wordmark">{{ APP_NAME }}</router-link>

      <nav aria-label="Điều hướng chính" class="d-none d-md-flex header-nav">
        <router-link
          v-for="l in links"
          :key="l.title"
          :to="l.to"
          class="header-link"
          :class="{ 'header-link--active': l.active }"
          :aria-current="l.active ? 'page' : undefined"
        >
          {{ l.title }}
        </router-link>
      </nav>

      <div class="d-flex align-center ga-2">
        <UserMenu v-if="auth.isAuthenticated" />
        <template v-else>
          <v-btn variant="text" class="d-none d-sm-inline-flex" :to="{ name: 'register' }">Đăng ký</v-btn>
          <v-btn color="primary" variant="flat" :to="{ name: 'login' }">Đăng nhập</v-btn>
        </template>
        <v-btn class="d-md-none" icon="mdi-menu" variant="text" aria-label="Mở menu" @click="drawer = !drawer" />
      </div>
    </div>
  </v-app-bar>

  <v-navigation-drawer v-model="drawer" location="right" temporary width="280">
    <v-list nav>
      <v-list-item v-for="l in links" :key="l.title" :to="l.to" :title="l.title" :active="l.active" color="primary" />
      <v-list-item v-if="!auth.isAuthenticated" :to="{ name: 'register' }" title="Đăng ký" color="primary" />
    </v-list>
  </v-navigation-drawer>
</template>

<style scoped>
.header-inner {
  width: 100%;
  max-width: 1280px;
  margin: 0 auto;
  padding: 0 16px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
}
.wordmark {
  font-size: 1.25rem;
  font-weight: 700;
  letter-spacing: -0.02em;
  white-space: nowrap;
  color: rgb(var(--v-theme-ink));
  text-decoration: none;
}
.header-nav {
  gap: 28px;
}
.header-link {
  padding: 4px 0;
  font-size: 0.875rem;
  font-weight: 500;
  white-space: nowrap;
  color: #475569;
  text-decoration: none;
  border-bottom: 2px solid transparent;
}
.header-link:hover {
  color: rgb(var(--v-theme-ink));
  border-color: #cbd5e1;
}
.header-link--active,
.header-link--active:hover {
  color: rgb(var(--v-theme-primary));
  border-color: currentColor;
}
</style>
