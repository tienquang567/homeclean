import { createVuetify } from 'vuetify'

export default createVuetify({
  icons: { defaultSet: 'mdi' },
  theme: {
    defaultTheme: 'light',
    themes: {
      light: {
        colors: { primary: '#1E88E5', secondary: '#26A69A' },
      },
    },
  },
})
