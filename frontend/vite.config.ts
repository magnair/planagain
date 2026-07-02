import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
// base is the GitHub Pages project path. Overridable via VITE_BASE for other hosts.
export default defineConfig({
  base: process.env.VITE_BASE ?? '/planagain/',
  plugins: [react()],
})
