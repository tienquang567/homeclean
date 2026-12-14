import { defineStore } from 'pinia'
import { nextTick, ref } from 'vue'

// Thong bao nho (snackbar) dung chung toan app
export const useNotifyStore = defineStore('notify', () => {
  const visible = ref(false)
  const text = ref('')
  const color = ref('success')

  async function show(message, type = 'success') {
    // Dang hien thong bao cu -> tat roi bat lai de snackbar dem lai thoi gian tu dau
    if (visible.value) {
      visible.value = false
      await nextTick()
    }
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
