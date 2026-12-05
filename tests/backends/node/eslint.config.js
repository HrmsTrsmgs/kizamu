import { defineConfig } from 'eslint/config'
import config from '../../../src/backends/node/eslint.config.js'

export default defineConfig(config, {
  files: ['**/*.ts'],
  rules: { 'no-restricted-imports': 'off' },
})
