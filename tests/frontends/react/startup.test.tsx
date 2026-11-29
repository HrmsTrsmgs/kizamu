import { act, fireEvent, screen, waitFor } from '@testing-library/react'
import type { Root } from 'react-dom/client'
import { afterEach, describe, it, vi } from 'vitest'

let root: Root | undefined

vi.mock('react-dom/client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('react-dom/client')>()
  return {
    ...actual,
    createRoot: (...args: Parameters<typeof actual.createRoot>) => {
      root = actual.createRoot(...args)
      return root
    },
  }
})

describe('通常起動', () => {
  afterEach(() => {
    act(() => root?.unmount())
    root = undefined
    vi.unstubAllGlobals()
    document.body.innerHTML = ''
  })

  it('Google認証を受けて記録一覧を取得すると受け取ったIDトークンをBearer認証で送ります', async () => {
    stubGoogleSignIn('google-id-token')
    const fetchMock = vi.fn<typeof fetch>(async input => Response.json(input === '/api/time-records' ? [] : { status: 'ok' }))
    vi.stubGlobal('fetch', fetchMock)
    document.body.innerHTML = '<div id="root"></div>'

    await import('../../../src/frontends/react/src/main')
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => {
      const authorizations = fetchMock.mock.calls
        .filter(([url]) => url === '/api/time-records')
        .map(([, options]) => new Headers(options?.headers).get('Authorization'))
      authorizations.should.include('Bearer google-id-token')
    })
  })
})

function stubGoogleSignIn(credential: string) {
  let receiveCredential: ((response: { credential: string }) => void) | undefined
  vi.stubGlobal('google', {
    accounts: { id: {
      initialize: ({ callback }: { callback: (response: { credential: string }) => void }) => {
        receiveCredential = callback
      },
      renderButton: (container: HTMLElement) => {
        const button = document.createElement('button')
        button.textContent = 'Googleアカウントでログイン'
        button.onclick = () => receiveCredential?.({ credential })
        container.appendChild(button)
      },
    } },
  })
}
