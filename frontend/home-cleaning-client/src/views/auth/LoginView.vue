<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../../stores/auth'
import { getErrorMessage } from '../../utils/apiError'
import { rules } from '../../utils/validators'
import { safeRedirect } from '../../utils/roles'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const form = ref(null)
const email = ref('')
const password = ref('')
const showPassword = ref(false)
const loading = ref(false)
const error = ref('')

async function submit() {
  const { valid } = await form.value.validate()
  if (!valid) return
  loading.value = true
  error.value = ''
  try {
    await auth.login(email.value, password.value)
    router.replace(safeRedirect(route.query.redirect) || auth.homeRoute)
  } catch (e) {
    error.value = getErrorMessage(e)
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <v-container class="py-10" style="max-width: 460px">
    <v-card elevation="2">
      <v-card-title class="text-h5 pt-6 px-6">Đăng nhập</v-card-title>
      <v-card-text class="px-6">
        <v-alert v-if="route.query.expired" type="warning" variant="tonal" density="compact" class="mb-4">
          Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.
        </v-alert>
        <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">{{ error }}</v-alert>

        <v-form ref="form" @submit.prevent="submit">
          <v-text-field
            v-model="email"
            label="Email"
            type="email"
            autocomplete="username"
            prepend-inner-icon="mdi-email-outline"
            :rules="[rules.required('Vui lòng nhập email'), rules.email]"
            class="mb-2"
          />
          <v-text-field
            v-model="password"
            label="Mật khẩu"
            :type="showPassword ? 'text' : 'password'"
            autocomplete="current-password"
            prepend-inner-icon="mdi-lock-outline"
            :append-inner-icon="showPassword ? 'mdi-eye-off' : 'mdi-eye'"
            :rules="[rules.required('Vui lòng nhập mật khẩu')]"
            @click:append-inner="showPassword = !showPassword"
          />
          <v-btn type="submit" color="primary" block size="large" class="mt-4" :loading="loading">Đăng nhập</v-btn>
        </v-form>
      </v-card-text>
      <v-card-actions class="justify-center pb-6">
        Chưa có tài khoản?
        <v-btn variant="text" color="primary" :to="{ name: 'register' }">Đăng ký</v-btn>
      </v-card-actions>
    </v-card>
  </v-container>
</template>
