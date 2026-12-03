import { configDefaults, defineConfig } from 'vitest/config'
import baseConfig from './vitest.config.js'

export default defineConfig({
  ...baseConfig,
  test: { ...baseConfig.test, include: ['**/*.integration.test.ts'], exclude: configDefaults.exclude },
})
