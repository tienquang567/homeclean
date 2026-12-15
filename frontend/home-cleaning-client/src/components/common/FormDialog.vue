<script setup>
import { ref } from 'vue'

// Hop thoai co form dung chung (D21): kiem tra form roi moi phat "submit".
// Noi dung form dat trong slot mac dinh; loi tu server truyen qua prop "error".
defineProps({
  title: { type: String, required: true },
  submitText: { type: String, default: 'Lưu' },
  submitColor: { type: String, default: 'primary' },
  cancelText: { type: String, default: 'Huỷ' },
  loading: { type: Boolean, default: false },
  error: { type: String, default: '' },
  maxWidth: { type: [Number, String], default: 520 },
})
const emit = defineEmits(['submit'])
const open = defineModel({ type: Boolean, default: false })

const form = ref(null)

async function submit() {
  const { valid } = await form.value.validate()
  if (valid) emit('submit')
}
</script>

<template>
  <v-dialog v-model="open" :max-width="maxWidth" :persistent="loading">
    <v-card>
      <v-card-title class="text-wrap">{{ title }}</v-card-title>
      <v-form ref="form" class="dialog-form" @submit.prevent="submit">
        <v-card-text>
          <v-alert v-if="error" type="error" variant="tonal" density="compact" class="mb-4">{{ error }}</v-alert>
          <slot />
        </v-card-text>
        <v-card-actions>
          <v-spacer />
          <v-btn variant="text" :disabled="loading" @click="open = false">{{ cancelText }}</v-btn>
          <v-btn type="submit" :color="submitColor" variant="flat" :loading="loading">{{ submitText }}</v-btn>
        </v-card-actions>
      </v-form>
    </v-card>
  </v-dialog>
</template>
