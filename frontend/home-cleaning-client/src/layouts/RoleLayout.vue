<script setup>
import { computed, ref } from 'vue'
import { useDisplay } from 'vuetify'
import { useAuthStore } from '../stores/auth'
import { ROLE_LABELS, ROLE_MENUS } from '../utils/roles'
import UserMenu from '../components/common/UserMenu.vue'

// Mot layout dung chung cho ca 3 vai tro; menu lay theo vai tro (utils/roles.js)
const auth = useAuthStore()
const { mobile } = useDisplay()
const drawer = ref(null) // null: Vuetify tu mo tren may tinh, dong tren dien thoai
const menu = computed(() => ROLE_MENUS[auth.role] ?? [])
</script>

<template>
  <v-app-bar color="primary" density="comfortable" flat>
    <v-app-bar-nav-icon @click="drawer = !drawer" />
    <v-app-bar-title>
      <router-link to="/" class="text-white text-decoration-none">
        <v-icon icon="mdi-broom" class="mr-1" />Dọn dẹp tại nhà
      </router-link>
    </v-app-bar-title>
    <v-chip size="small" variant="outlined" class="mr-2 d-none d-sm-flex">{{ ROLE_LABELS[auth.role] }}</v-chip>
    <UserMenu />
  </v-app-bar>

  <v-navigation-drawer v-model="drawer" :temporary="mobile">
    <v-list nav density="comfortable">
      <v-list-item
        v-for="item in menu"
        :key="item.to"
        :to="item.to"
        :prepend-icon="item.icon"
        :title="item.title"
        :exact="item.exact"
      />
    </v-list>
  </v-navigation-drawer>

  <v-main>
    <v-container class="py-6" style="max-width: 1100px">
      <router-view />
    </v-container>
  </v-main>
</template>
