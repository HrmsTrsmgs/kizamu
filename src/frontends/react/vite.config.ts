import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: { port: 5173, proxy: {
    /** 開発時にバックエンドへ転送する API パスの先頭部分。 */
    '/api': 'http://localhost:5213'
  } },
})
