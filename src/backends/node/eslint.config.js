import js from '@eslint/js'
import { defineConfig } from 'eslint/config'
import globals from 'globals'
import tseslint from 'typescript-eslint'

export default defineConfig(
  { ignores: ['dist'] },
  {
    extends: [js.configs.recommended, tseslint.configs.recommended],
    files: ['**/*.ts'],
    languageOptions: { globals: globals.node },
  },
  {
    files: ['application/**/*.ts'],
    rules: {
      'no-restricted-imports': ['error', { patterns: ['**/api/**', '**/infrastructure/**'] }],
    },
  },
  {
    files: ['infrastructure/**/*.ts'],
    rules: {
      'no-restricted-imports': ['error', { patterns: ['**/api/**'] }],
    },
  },
  {
    files: ['api/**/*.ts'],
    rules: {
      'no-restricted-imports': ['error', { patterns: ['**/infrastructure/**'] }],
    },
  },
)
