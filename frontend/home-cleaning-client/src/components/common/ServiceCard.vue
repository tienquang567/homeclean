<script setup>
import ServiceImage from './ServiceImage.vue'
import { durationText, priceText, PRICING_TYPES } from '../../utils/labels'

// The dich vu tren trang cong khai (SV-05)
defineProps({ service: { type: Object, required: true } })
</script>

<template>
  <v-card :to="{ name: 'service-detail', params: { id: service.id } }" class="h-100 d-flex flex-column" hover>
    <ServiceImage :src="service.imageUrl" :alt="service.name" height="160" />
    <v-card-item>
      <div class="text-caption text-medium-emphasis">{{ service.categoryName }}</div>
      <v-card-title class="px-0 text-wrap" style="line-height: 1.3">{{ service.name }}</v-card-title>
    </v-card-item>
    <v-card-text class="pt-0 flex-grow-1">
      <div class="text-h6 text-primary">{{ priceText(service) }}</div>
      <div class="text-caption text-medium-emphasis">
        {{ PRICING_TYPES[service.pricingType]?.text }} · {{ durationText(service) }}
      </div>
    </v-card-text>
  </v-card>
</template>
