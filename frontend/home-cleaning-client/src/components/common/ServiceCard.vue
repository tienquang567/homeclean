<script setup>
import ServiceImage from './ServiceImage.vue'
import { formatMoney, PRICING_TYPES, publicDurationText, quantityText } from '../../utils/labels'

// The dich vu tren trang cong khai (SV-05)
defineProps({ service: { type: Object, required: true } })
</script>

<template>
  <v-card :to="{ name: 'service-detail', params: { id: service.id } }" class="service-card h-100 d-flex flex-column">
    <ServiceImage :src="service.imageUrl" :alt="service.name" :category-id="service.categoryId" height="220" class="flex-grow-0" />
    <div class="pa-5 d-flex flex-column flex-grow-1">
      <div class="text-caption font-weight-medium text-primary">{{ service.categoryName }}</div>
      <h3 class="text-subtitle-1 font-weight-bold mt-1">{{ service.name }}</h3>
      <p class="text-body-2 text-medium-emphasis mt-1 mb-4 clamp-2">{{ service.description }}</p>
      <div class="mt-auto pt-4 border-t d-flex align-baseline justify-space-between ga-2">
        <div>
          <span class="text-subtitle-1 font-weight-bold">{{ formatMoney(service.price) }}</span>
          <span class="text-caption text-medium-emphasis"> / {{ PRICING_TYPES[service.pricingType]?.unit }}</span>
        </div>
        <span class="text-caption font-weight-bold text-primary">Xem chi tiết →</span>
      </div>
      <div class="text-caption text-medium-emphasis">{{ quantityText(service) || publicDurationText(service) }}</div>
    </div>
  </v-card>
</template>

<style scoped>
.service-card {
  transition: transform 0.2s, box-shadow 0.2s;
}
.service-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 4px 12px rgba(15, 23, 42, 0.1) !important;
}
.clamp-2 {
  display: -webkit-box;
  -webkit-line-clamp: 2;
  line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}
</style>
