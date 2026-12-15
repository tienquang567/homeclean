import { createVuetify } from 'vuetify'
import { vi } from 'vuetify/locale'

const field = { variant: 'outlined', density: 'comfortable', color: 'primary' }

export default createVuetify({
  icons: { defaultSet: 'mdi' },
  // Chu co san cua Vuetify (phan trang bang, "Khong co du lieu"...) bang tieng Viet
  locale: { locale: 'vi', messages: { vi } },
  // Bang mau "HomeClean" (D54)
  theme: {
    defaultTheme: 'light',
    themes: {
      light: {
        colors: {
          background: '#F8FAFC',
          surface: '#FFFFFF',
          primary: '#0F766E',
          secondary: '#334155',
          success: '#15803D',
          warning: '#B45309',
          error: '#B91C1C',
          info: '#1D4ED8',
          'primary-soft': '#F0FDFA', // nen nhat cho khung nhan manh
          ink: '#0F172A', // thong bao nho (snackbar)
        },
        variables: { 'border-color': '#64748B', 'border-opacity': 0.22 },
      },
    },
  },
  defaults: {
    VBtn: { rounded: 'lg' },
    VCard: { flat: true, border: true },
    VAlert: { rounded: 'lg' },
    VTextField: field,
    VTextarea: field,
    VSelect: field,
    VAutocomplete: field,
  },
})
