import { describe, expect, it } from 'vitest'
import { useQuery } from '@tanstack/react-query'
import { renderHook, waitFor } from '@testing-library/react'
import { createElement, type ReactNode } from 'react'
import { QueryClientProvider } from '@tanstack/react-query'
import i18n from '../i18n'
import { queryClient } from './authStore'

describe('language switch', () => {
  it('refetches server-localized data without a reload', async () => {
    await i18n.changeLanguage('vi')
    queryClient.clear()
    const calls: string[] = []
    const wrapper = ({ children }: { children: ReactNode }) =>
      createElement(QueryClientProvider, { client: queryClient }, children)
    renderHook(
      () =>
        useQuery({
          queryKey: ['localized-sample'],
          queryFn: () => {
            calls.push(i18n.language)
            return Promise.resolve(i18n.language)
          },
        }),
      { wrapper },
    )
    await waitFor(() => expect(calls).toEqual(['vi']))

    await i18n.changeLanguage('en')

    await waitFor(() => expect(calls).toEqual(['vi', 'en']))
    await i18n.changeLanguage('vi')
  })
})
