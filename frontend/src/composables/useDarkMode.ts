import { ref } from 'vue'

const dark = ref(false)

export function useDarkMode() {
  function init() {
    const stored = localStorage.getItem('theme')
    const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches
    if (stored === 'dark' || (!stored && prefersDark)) {
      dark.value = true
      document.documentElement.classList.add('dark')
    }
  }

  function toggle() {
    dark.value = !dark.value
    if (dark.value) {
      document.documentElement.classList.add('dark')
      localStorage.setItem('theme', 'dark')
    } else {
      document.documentElement.classList.remove('dark')
      localStorage.setItem('theme', 'light')
    }
  }

  return { dark, init, toggle }
}
