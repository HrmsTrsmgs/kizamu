import { fireEvent, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, it, vi } from 'vitest'

describe('通常起動', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
    document.body.innerHTML = ''
  })

  it('Googleログインとログアウト後の再ログインで、それぞれのIDトークンを記録一覧の取得時にBearer形式で送ります', async () => {
    let credential = 'first-id-token'
    stubGoogleSignIn(() => credential)
    const fetchMock = vi.fn<typeof fetch>(async (input) => Response.json(input === '/api/time-records' ? [] : { status: 'ok' }))
    vi.stubGlobal('fetch', fetchMock)
    document.body.innerHTML = '<div id="root"></div>'

    await import('../../../src/frontends/react/src/main')
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))
    await screen.findByRole('button', { name: '記録を開始' })

    fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
    credential = 'next-id-token'
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => {
      const authorizations = fetchMock.mock.calls
        .filter(([url]) => url === '/api/time-records')
        .map(([, options]) => new Headers(options?.headers).get('Authorization'))
      authorizations.should.include('Bearer first-id-token')
      authorizations.should.include('Bearer next-id-token')
    })
    screen.getByRole('button', { name: '記録を開始' }).should.toBeInTheDocument()
  })
})

function stubGoogleSignIn(getCredential: () => string) {
  let receiveCredential: ((response: { credential: string }) => void) | undefined
  vi.stubGlobal('google', {
    accounts: { id: {
      initialize: ({ callback }: { callback: (response: { credential: string }) => void }) => {
        receiveCredential = callback
      },
      renderButton: (container: HTMLElement) => {
        const button = document.createElement('button')
        button.textContent = 'Googleアカウントでログイン'
        button.onclick = () => receiveCredential?.({ credential: getCredential() })
        container.appendChild(button)
      },
    } },
  })
}
