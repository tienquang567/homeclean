<script setup>
import { ref, onMounted } from 'vue'
import http from '../services/http'

const loading = ref(true)
const result = ref(null)
const error = ref('')

async function check() {
  loading.value = true
  error.value = ''
  result.value = null
  try {
    const { data } = await http.get('/health')
    result.value = data
  } catch (e) {
    error.value = e.message || 'Khong goi duoc Backend'
  } finally {
    loading.value = false
  }
}

onMounted(check)
</script>

<template>
  <v-container class="py-10" style="max-width: 640px">
    <v-card>
      <v-card-title>Kiểm tra hệ thống</v-card-title>
      <v-card-text>
        <v-progress-linear v-if="loading" indeterminate />
        <v-alert v-if="result" type="success" variant="tonal" class="mb-2">
          Backend hoạt động: <strong>{{ result.service }}</strong> ({{ result.status }})
          <div class="text-caption">Giờ máy chủ (UTC): {{ result.timeUtc }}</div>
        </v-alert>
        <v-alert v-if="error" type="error" variant="tonal">
          Không kết nối được Backend: {{ error }}
        </v-alert>
      </v-card-text>
      <v-card-actions>
        <v-btn color="primary" :loading="loading" @click="check">Kiểm tra lại</v-btn>
      </v-card-actions>
    </v-card>
  </v-container>
</template>
