import { ref, watch } from 'vue'

export const FONTS = [
  { label: 'Georgia', value: 'Georgia, serif' },
  { label: 'Palatino', value: "'Palatino Linotype', Palatino, serif" },
  { label: 'Times', value: "'Times New Roman', Times, serif" },
  { label: 'Courier', value: "'Courier New', Courier, monospace" },
  { label: 'Sistema', value: 'system-ui, -apple-system, sans-serif' },
]

export const SIZES = [
  { label: 'S', value: 14 },
  { label: 'M', value: 16 },
  { label: 'L', value: 18 },
  { label: 'XL', value: 20 },
  { label: 'XXL', value: 22 },
]

export const BG_COLORS = [
  { label: 'Papel',   value: '#faf7f2', dark: false },
  { label: 'Blanco',  value: '#ffffff', dark: false },
  { label: 'Sepia',   value: '#f4ecd8', dark: false },
  { label: 'Menta',   value: '#eef4f0', dark: false },
  { label: 'Pizarra', value: '#f0f2f5', dark: false },
  { label: 'Noche',   value: '#1c1917', dark: true  },
]

export const LINE_HEIGHTS = [
  { label: 'Compacto',  value: 1.5  },
  { label: 'Normal',    value: 1.85 },
  { label: 'Espaciado', value: 2.2  },
]

type Prefs = { font: string; size: number; bg: string; lineHeight: number }

const DEFAULTS: Prefs = { font: 'Georgia, serif', size: 16, bg: '#faf7f2', lineHeight: 1.85 }

function load(): Prefs {
  try { return { ...DEFAULTS, ...JSON.parse(localStorage.getItem('editorPrefs') || '{}') } }
  catch { return { ...DEFAULTS } }
}

const prefs = ref<Prefs>(load())

export function useEditorPrefs() {
  watch(prefs, v => localStorage.setItem('editorPrefs', JSON.stringify(v)), { deep: true })

  const isDarkBg = () => BG_COLORS.find(c => c.value === prefs.value.bg)?.dark ?? false

  return { prefs, isDarkBg, FONTS, SIZES, BG_COLORS, LINE_HEIGHTS }
}
