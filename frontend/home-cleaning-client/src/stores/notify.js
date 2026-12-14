import { defineStore } from 'pinia'
import { ref } from 'vue'

// Thong bao nho (snackbar) dung chung toan app
export const useNotifyStore = defineStore('notify', () => {
  const visible = ref(false)
  const text = ref('')
  const color = ref('success')

  function show(message, type = 'success') {
    text.value = message
    color.value = type
    visible.value = true
  }

  return {
    visible, text, color, show,
    success: (m) => show(m, 'success'),
    error: (m) => show(m, 'error'),
    info: (m) => show(m, 'info'),
  }
})
