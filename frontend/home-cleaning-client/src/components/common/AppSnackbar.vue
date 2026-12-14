<script setup>
import { useNotifyStore } from '../../stores/notify'

const notify = useNotifyStore()
</script>

<template>
  <v-snackbar v-model="notify.visible" :color="notify.color" timeout="3500" location="top right">
    {{ notify.text }}
    <template #actions>
      <v-btn variant="text" icon="mdi-close" @click="notify.visible = false" />
    </template>
  </v-snackbar>
</template>
