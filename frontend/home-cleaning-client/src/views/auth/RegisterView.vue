<script setup>
import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../../stores/auth'
import { useNotifyStore } from '../../stores/notify'
import { getErrorCode, getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { rules } from '../../utils/validators'

// Dang ky Khach hang / Nhan vien (AU-01, AU-02). Vai tro that do server quyet dinh tu accountType (D24, D28).
const auth = useAuthStore()
const notify = useNotifyStore()
const route = useRoute()
const router = useRouter()

const form = ref(null)
const model = reactive({
  // Mac dinh Customer; mo san lua chon Nhan vien qua ?type=Worker
  accountType: route.query.type === 'Worker' ? 'Worker' : 'Customer',
  fullName: '',
  email: '',
  phone: '',
  password: '',
  confirmPassword: '',
})
const showPassword = ref(false)
const loading = ref(false)
const error = ref('')
const fieldErrors = ref({})

const accountTypes = [
  { value: 'Customer', title: 'Tôi muốn đặt dịch vụ', subtitle: 'Khách hàng', icon: 'mdi-home-heart' },
  { value: 'Worker', title: 'Tôi muốn nhận việc dọn dẹp', subtitle: 'Nhân viên (cần Admin duyệt)', icon: 'mdi-broom' },
]

function clearFieldError(field) {
  if (fieldErrors.value[field]) fieldErrors.value = { ...fieldErrors.value, [field]: undefined }
}

async function submit() {
  const { valid } = await form.value.validate()
  if (!valid) return
  loading.value = true
  error.value = ''
  fieldErrors.value = {}
  try {
    const user = await auth.register({
      accountType: model.accountType,
      fullName: model.fullName.trim(),
      email: model.email.trim(),
      phone: model.phone.trim(),
      password: model.password,
    })
    notify.success(user.role === 'Worker'
      ? 'Đăng ký thành công. Hồ sơ của bạn đang chờ quản trị viên duyệt.'
      : 'Đăng ký thành công. Chào mừng bạn!')
    router.replace(auth.homeRoute)
  } catch (e) {
    error.value = getErrorMessage(e)
    fieldErrors.value = getFieldErrors(e)
    if (getErrorCode(e) === 'AUTH_EMAIL_EXISTS') fieldErrors.value = { email: ['Email này đã được đăng ký'] }
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <v-container class="py-8" style="max-width: 560px">
    <v-card elevation="2">
      <v-card-title class="text-h5 pt-6 px-6">Tạo tài khoản</v-card-title>
      <v-card-text class="px-6">
        <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">{{ error }}</v-alert>

        <v-form ref="form" @submit.prevent="submit">
          <div class="text-subtitle-2 mb-2">Bạn là ai?</div>
          <v-item-group v-model="model.accountType" mandatory class="mb-4">
            <v-row dense>
              <v-col v-for="t in accountTypes" :key="t.value" cols="12" sm="6">
                <v-item v-slot="{ isSelected, toggle }" :value="t.value">
                  <v-card
                    :color="isSelected ? 'primary' : undefined"
                    :variant="isSelected ? 'tonal' : 'outlined'"
                    class="pa-3 h-100"
                    @click="toggle"
                  >
                    <div class="d-flex align-center">
                      <v-icon :icon="t.icon" size="28" class="mr-3" />
                      <div>
                        <div class="font-weight-medium">{{ t.title }}</div>
                        <div class="text-caption">{{ t.subtitle }}</div>
                      </div>
                    </div>
                  </v-card>
                </v-item>
              </v-col>
            </v-row>
          </v-item-group>

          <v-text-field
            v-model="model.fullName"
            label="Họ và tên"
            prepend-inner-icon="mdi-account-outline"
            :rules="[rules.required('Vui lòng nhập họ tên'), rules.minLength(2), rules.maxLength(100)]"
            :error-messages="fieldErrors.fullName"
            class="mb-1"
            @update:model-value="clearFieldError('fullName')"
          />
          <v-text-field
            v-model="model.email"
            label="Email"
            type="email"
            autocomplete="username"
            prepend-inner-icon="mdi-email-outline"
            :rules="[rules.required('Vui lòng nhập email'), rules.email, rules.maxLength(256)]"
            :error-messages="fieldErrors.email"
            class="mb-1"
            @update:model-value="clearFieldError('email')"
          />
          <v-text-field
            v-model="model.phone"
            label="Số điện thoại"
            type="tel"
            prepend-inner-icon="mdi-phone-outline"
            :rules="[rules.required('Vui lòng nhập số điện thoại'), rules.phone]"
            :error-messages="fieldErrors.phone"
            class="mb-1"
            @update:model-value="clearFieldError('phone')"
          />
          <v-text-field
            v-model="model.password"
            label="Mật khẩu"
            :type="showPassword ? 'text' : 'password'"
            autocomplete="new-password"
            prepend-inner-icon="mdi-lock-outline"
            :append-inner-icon="showPassword ? 'mdi-eye-off' : 'mdi-eye'"
            hint="Ít nhất 8 ký tự, gồm cả chữ và số"
            :rules="[rules.required('Vui lòng nhập mật khẩu'), rules.password]"
            :error-messages="fieldErrors.password"
            class="mb-1"
            @update:model-value="clearFieldError('password')"
            @click:append-inner="showPassword = !showPassword"
          />
          <v-text-field
            v-model="model.confirmPassword"
            label="Nhập lại mật khẩu"
            :type="showPassword ? 'text' : 'password'"
            autocomplete="new-password"
            prepend-inner-icon="mdi-lock-check-outline"
            :rules="[rules.required('Vui lòng nhập lại mật khẩu'), rules.sameAs(() => model.password)]"
          />

          <v-btn type="submit" color="primary" block size="large" class="mt-4" :loading="loading">Đăng ký</v-btn>
        </v-form>
      </v-card-text>
      <v-card-actions class="justify-center pb-6">
        Đã có tài khoản?
        <v-btn variant="text" color="primary" :to="{ name: 'login' }">Đăng nhập</v-btn>
      </v-card-actions>
    </v-card>
  </v-container>
</template>
