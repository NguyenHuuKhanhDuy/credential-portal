import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import tseslint from 'typescript-eslint'

export default tseslint.config(
  { ignores: ['dist', 'src/shared/api/generated', 'playwright-report', 'test-results'] },
  {
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    files: ['**/*.{ts,tsx}'],
    languageOptions: { ecmaVersion: 2023, globals: globals.browser },
    plugins: { 'react-hooks': reactHooks },
    rules: {
      ...reactHooks.configs.recommended.rules,
      // UI kit rule: no Tailwind/MUI, no hand-picked hex colors in features.
      'no-restricted-imports': ['error', { patterns: ['@mui/*', '@emotion/*', 'styled-components', 'tailwindcss*', 'tailwind-merge'] }],
    },
  },
  {
    files: ['src/features/**/*.{ts,tsx}'],
    rules: {
      'no-restricted-syntax': [
        'error',
        { selector: "JSXAttribute[name.name='style']", message: 'Không dùng style inline trong màn hình (chỉ width % / chiều cao khung bảng qua helper của shared/ui).' },
        { selector: "Literal[value=/^#[0-9a-fA-F]{3,8}$/]", message: 'Không tự đặt màu hex; dùng token của ui-kit.css.' },
      ],
    },
  },
  {
    // The kit page is a deliberate exception (it shows color tokens).
    files: ['src/features/kit/**/*.{ts,tsx}'],
    rules: { 'no-restricted-syntax': 'off' },
  },
)
