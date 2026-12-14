import { createVuetify } from 'vuetify'
import { vi } from 'vuetify/locale'

export default createVuetify({
  icons: { defaultSet: 'mdi' },
  // Chu co san cua Vuetify (phan trang bang, "Khong co du lieu"...) bang tieng Viet
  locale: { locale: 'vi', messages: { vi } },
  theme: {
    defaultTheme: 'light',
    themes: {
      light: {
        colors: { primary: '#1E88E5', secondary: '#26A69A' },
      },
    },
  },
})
