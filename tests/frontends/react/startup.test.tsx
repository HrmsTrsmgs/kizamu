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
    /** 記録一覧は空の配列、その他の呼び出しには稼働応答を返し、各要求のヘッダーを記録します。 */
    const fetchMock = vi.fn<typeof fetch>(
      /** @param input 画面から fetch に渡された要求先。 */
      async input => Response.json(input === '/api/time-records' ? [] : {
      /** API が稼働していることを示す応答の状態値。 */
      status: 'ok'
    }))
    vi.stubGlobal('fetch', fetchMock)
    document.body.innerHTML = '<div id="root"></div>'

    await act(async () => { await import('../../../src/frontends/react/src/main') })
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => {
      /** 記録一覧への要求だけを抽出した認証ヘッダー。ボタンクリックで得たトークンと照合します。 */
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

/**
 * Googleの標準ボタンをクリックで資格情報を通知するボタンに置き換え、通常起動からログインを試せるようにします。
 * @param credentials ログインごとに順番に通知する Google ID トークン。
 */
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
    }
    },
  })
}
