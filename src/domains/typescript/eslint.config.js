import js from '@eslint/js'
import { defineConfig } from 'eslint/config'
import tseslint from 'typescript-eslint'

/** ESLintのセレクター内部でも使える相対モジュール接頭辞の正規表現。 */
const ownModulePrefix = String.raw`\x2e\x2f`
/** Domain自身のモジュール以外に参照を許可する日時ライブラリ。 */
const dateTimeLibrary = 'temporal-polyfill'
/** 許可された参照先以外への依存を検出した際に表示する診断。 */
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
