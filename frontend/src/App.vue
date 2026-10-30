<script setup lang="ts">
import { onMounted } from 'vue'
import { useDarkMode } from './composables/useDarkMode'

const { init } = useDarkMode()
onMounted(init)
</script>

<template>
  <RouterView />
</template>
