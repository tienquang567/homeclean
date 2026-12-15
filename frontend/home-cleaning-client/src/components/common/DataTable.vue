<script setup>
import { computed } from 'vue'

// Bang dung chung (D21) boc v-data-table-server: phan trang o server theo D36 ({ items, total, page, pageSize }).
// Trang cha giu page/pageSize (v-model) va tai du lieu khi nhan su kien "load".
// Man hinh nho (< 960px): moi dong thanh mot the "nhan - noi dung" (D54), CSS trong main.css.
// O tung cot co the tuy bien qua slot giong v-data-table: #item.<key>="{ item }".
const props = defineProps({
  headers: { type: Array, required: true },
  items: { type: Array, default: () => [] },
  total: { type: Number, default: 0 },
  loading: { type: Boolean, default: false },
  itemValue: { type: String, default: 'id' },
  noDataText: { type: String, default: 'Không có dữ liệu' },
})
const emit = defineEmits(['load'])

const page = defineModel('page', { type: Number, default: 1 })
const pageSize = defineModel('pageSize', { type: Number, default: 20 })

// Backend chua ho tro sap xep tuy chon -> tat sap xep o moi cot
const tableHeaders = computed(() => props.headers.map((h) => ({ sortable: false, ...h })))

function onOptions(options) {
  emit('load', { page: options.page, pageSize: options.itemsPerPage })
}
</script>

<template>
  <v-data-table-server
    v-model:page="page"
    v-model:items-per-page="pageSize"
    :headers="tableHeaders"
    :items="items"
    :items-length="total"
    :loading="loading"
    :item-value="itemValue"
    :items-per-page-options="[10, 20, 50]"
    :no-data-text="noDataText"
    loading-text="Đang tải..."
    :mobile="null"
    mobile-breakpoint="md"
    hover
    @update:options="onOptions"
  >
    <template v-for="(_, name) in $slots" #[name]="slotProps">
      <slot :name="name" v-bind="slotProps || {}" />
    </template>
  </v-data-table-server>
</template>
