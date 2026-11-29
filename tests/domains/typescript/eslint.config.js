import js from '@eslint/js'
import { defineConfig } from 'eslint/config'
import globals from 'globals'
import tseslint from 'typescript-eslint'

export default defineConfig({
  extends: [js.configs.recommended, tseslint.configs.recommended],
  files: ['**/*.{ts,mts}'],
  languageOptions: { globals: globals.node },
})
