import js from '@eslint/js'
import { defineConfig } from 'eslint/config'
import tseslint from 'typescript-eslint'

// Use the regex spelling of "./" that also works inside an ESLint selector.
const ownModulePrefix = String.raw`\x2e\x2f`
const dateTimeLibrary = 'temporal-polyfill'
const dependencyMessage = 'Domain only imports its own modules and the date/time library.'

export default defineConfig(
  { ignores: ['dist'] },
  {
    extends: [js.configs.recommended, tseslint.configs.recommended],
    files: ['**/*.ts'],
    rules: {
      'no-restricted-imports': ['error', { patterns: [{
        regex: `^(?!${ownModulePrefix}|${dateTimeLibrary}$).*`,
        message: dependencyMessage,
      }] }],
      'no-restricted-syntax': ['error',
        { selector: 'ImportExpression', message: 'Domain dependencies must be statically inspectable.' },
        {
          selector: `TSImportType:not([source.value=/^${ownModulePrefix}/]):not([source.value="${dateTimeLibrary}"])`,
          message: dependencyMessage,
        },
      ],
      'no-restricted-globals': ['error', 'fetch', 'XMLHttpRequest', 'window', 'document', 'navigator', 'self', 'globalThis', 'process'],
    },
  },
)
