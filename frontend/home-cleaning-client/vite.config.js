import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import vuetify from 'vite-plugin-vuetify'

// Backend dev chay o http://localhost:5073 (xem backend/HomeCleaning.Api/Properties/launchSettings.json).
// Co the doi bang bien moi truong API_TARGET (vi du khi chay thu backend o cong khac).
const apiTarget = process.env.API_TARGET || 'http://localhost:5073'

export default defineConfig({
  plugins: [vue(), vuetify({ autoImport: true })],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: apiTarget, changeOrigin: true },
      '/uploads': { target: apiTarget, changeOrigin: true },
    },
  },
})
