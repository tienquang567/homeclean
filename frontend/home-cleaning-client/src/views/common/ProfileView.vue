<script setup>
import { reactive, ref } from 'vue'
import { useAuthStore } from '../../stores/auth'
import { useNotifyStore } from '../../stores/notify'
import { getErrorMessage, getFieldErrors } from '../../utils/apiError'
import { rules } from '../../utils/validators'
import { ROLE_LABELS } from '../../utils/roles'

// Ho so ca nhan + doi mat khau (AU-05). Dung chung cho ca 3 vai tro.
const auth = useAuthStore()
const notify = useNotifyStore()

const profileForm = ref(null)
const profile = reactive({
  fullName: auth.user?.fullName ?? '',
  phone: auth.user?.phone ?? '',
  address: auth.user?.address ?? '',
})
const savingProfile = ref(false)
const profileError = ref('')
const profileFieldErrors = ref({})

const passwordForm = ref(null)
const passwords = reactive({ current: '', next: '', confirm: '' })
const showPasswords = ref(false)
const savingPassword = ref(false)
const passwordError = ref('')

async function saveProfile() {
  const { valid } = await profileForm.value.validate()
  if (!valid) return
  savingProfile.value = true
  profileError.value = ''
  profileFieldErrors.value = {}
  try {
    await auth.updateProfile({
      fullName: profile.fullName.trim(),
      phone: profile.phone.trim(),
      address: profile.address?.trim() || null,
    })
    notify.success('Đã lưu hồ sơ.')
  } catch (e) {
    profileError.value = getErrorMessage(e)
    profileFieldErrors.value = getFieldErrors(e)
  } finally {
    savingProfile.value = false
  }
}

async function changePassword() {
  const { valid } = await passwordForm.value.validate()
  if (!valid) return
  savingPassword.value = true
  passwordError.value = ''
  try {
    await auth.changePassword(passwords.current, passwords.next)
    notify.success('Đã đổi mật khẩu.')
    passwordForm.value.reset()
  } catch (e) {
    passwordError.value = getErrorMessage(e)
  } finally {
    savingPassword.value = false
  }
}
</script>

<template>
  <h1 class="text-h5 mb-4">Hồ sơ cá nhân</h1>
  <v-row>
    <v-col cols="12" md="7">
      <v-card>
        <v-card-title>Thông tin cá nhân</v-card-title>
        <v-card-text>
          <v-alert v-if="profileError" type="error" variant="tonal" density="compact" class="mb-4">{{ profileError }}</v-alert>
          <v-form ref="profileForm" @submit.prevent="saveProfile">
            <v-text-field :model-value="auth.user?.email" label="Email (không đổi được)" readonly variant="filled" class="mb-1" />
            <v-text-field :model-value="ROLE_LABELS[auth.role]" label="Vai trò" readonly variant="filled" class="mb-1" />
            <v-text-field
              v-model="profile.fullName"
              label="Họ và tên"
              :rules="[rules.required('Vui lòng nhập họ tên'), rules.minLength(2), rules.maxLength(100)]"
              :error-messages="profileFieldErrors.fullName"
              class="mb-1"
            />
            <v-text-field
              v-model="profile.phone"
              label="Số điện thoại"
              type="tel"
              :rules="[rules.required('Vui lòng nhập số điện thoại'), rules.phone]"
              :error-messages="profileFieldErrors.phone"
              class="mb-1"
            />
            <v-textarea
              v-model="profile.address"
              label="Địa chỉ (không bắt buộc)"
              rows="2"
              auto-grow
              counter="300"
              :rules="[rules.maxLength(300)]"
              :error-messages="profileFieldErrors.address"
            />
            <v-btn type="submit" color="primary" class="mt-2" :loading="savingProfile">Lưu thay đổi</v-btn>
          </v-form>
        </v-card-text>
      </v-card>
    </v-col>

    <v-col cols="12" md="5">
      <v-card>
        <v-card-title>Đổi mật khẩu</v-card-title>
        <v-card-text>
          <v-alert v-if="passwordError" type="error" variant="tonal" density="compact" class="mb-4">{{ passwordError }}</v-alert>
          <v-form ref="passwordForm" @submit.prevent="changePassword">
            <v-text-field
              v-model="passwords.current"
              label="Mật khẩu hiện tại"
              :type="showPasswords ? 'text' : 'password'"
              autocomplete="current-password"
              :append-inner-icon="showPasswords ? 'mdi-eye-off' : 'mdi-eye'"
              :rules="[rules.required('Vui lòng nhập mật khẩu hiện tại')]"
              class="mb-1"
              @click:append-inner="showPasswords = !showPasswords"
            />
            <v-text-field
              v-model="passwords.next"
              label="Mật khẩu mới"
              :type="showPasswords ? 'text' : 'password'"
              autocomplete="new-password"
              hint="Ít nhất 8 ký tự, gồm cả chữ và số"
              :rules="[
                rules.required('Vui lòng nhập mật khẩu mới'),
                rules.password,
                (v) => v !== passwords.current || 'Mật khẩu mới phải khác mật khẩu hiện tại',
              ]"
              class="mb-1"
            />
            <v-text-field
              v-model="passwords.confirm"
              label="Nhập lại mật khẩu mới"
              :type="showPasswords ? 'text' : 'password'"
              autocomplete="new-password"
              :rules="[rules.required('Vui lòng nhập lại mật khẩu mới'), rules.sameAs(() => passwords.next)]"
            />
            <v-btn type="submit" color="primary" variant="tonal" class="mt-2" :loading="savingPassword">Đổi mật khẩu</v-btn>
          </v-form>
        </v-card-text>
      </v-card>
    </v-col>
  </v-row>
</template>
