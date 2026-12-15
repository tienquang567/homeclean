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
  <div>
    <h1 class="text-h5 mb-1">Đăng nhập</h1>
    <p class="text-body-2 text-medium-emphasis mb-6">Dùng chung cho khách hàng, nhân viên và quản trị viên.</p>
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
  </div>
</template>
