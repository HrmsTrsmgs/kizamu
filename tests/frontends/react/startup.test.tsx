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

  it('ログアウト後に再ログインすると新しいIDトークンをBearer認証で送ります', async () => {
    stubGoogleSignIn(['google-id-token', 'next-id-token'])
    const fetchMock = vi.fn<typeof fetch>(async input => Response.json(input === '/api/time-records' ? [] : { status: 'ok' }))
    vi.stubGlobal('fetch', fetchMock)
    document.body.innerHTML = '<div id="root"></div>'

    await act(async () => { await import('../../../src/frontends/react/src/main') })
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => {
      const authorizations = fetchMock.mock.calls
        .filter(([url]) => url === '/api/time-records')
        .map(([, options]) => new Headers(options?.headers).get('Authorization'))
      authorizations.should.include('Bearer google-id-token')
    })

    fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => {
      const authorizations = fetchMock.mock.calls
        .filter(([url]) => url === '/api/time-records')
        .map(([, options]) => new Headers(options?.headers).get('Authorization'))
      authorizations.should.include('Bearer next-id-token')
    })
  })
})

function stubGoogleSignIn(credentials: string[]) {
  let index = 0
  let receiveCredential: ((response: { credential: string, state?: string }) => void) | undefined
  vi.stubGlobal('google', {
    accounts: { id: {
      initialize: ({ callback }: { callback: (response: { credential: string, state?: string }) => void }) => {
        receiveCredential = callback
      },
      renderButton: (container: HTMLElement, options: { state?: string }) => {
        const button = document.createElement('button')
        button.textContent = 'Googleアカウントでログイン'
        button.onclick = () => receiveCredential?.({ credential: credentials[index++], state: options.state })
        container.appendChild(button)
      },
    } },
  })
}
