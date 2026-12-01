import { fireEvent, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, it, vi } from 'vitest'

describe('通常起動', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
    document.body.innerHTML = ''
  })

  it('Google認証を受けて記録一覧を取得すると受け取ったIDトークンをBearer認証で送ります', async () => {
    stubGoogleSignIn('google-id-token')
    /** 記録一覧は空の配列、その他の呼び出しには稼働応答を返し、各要求のヘッダーを記録します。 */
    const fetchMock = vi.fn<typeof fetch>(
      /** @param input 画面から fetch に渡された要求先。 */
      async input => Response.json(input === '/api/time-records' ? [] : {
      /** API が稼働していることを示す応答の状態値。 */
      status: 'ok'
    }))
    vi.stubGlobal('fetch', fetchMock)
    document.body.innerHTML = '<div id="root"></div>'

    await import('../../../src/frontends/react/src/main')
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => {
      /** 記録一覧への要求だけを抽出した認証ヘッダー。ボタンクリックで得たトークンと照合します。 */
      const authorizations = fetchMock.mock.calls
        .filter(([url]) => url === '/api/time-records')
        .map(([, options]) => new Headers(options?.headers).get('Authorization'))
      authorizations.should.include('Bearer google-id-token')
    })
  })
})

/**
 * Googleの標準ボタンをクリックで資格情報を通知するボタンに置き換え、通常起動からログインを試せるようにします。
 * @param credential ログイン成功を模擬する Google ID トークン。
 */
function stubGoogleSignIn(credential: string) {
  /** Googleの初期化時に渡された通知先を、後からボタンクリックで呼び出すために保持します。 */
  let receiveCredential: ((/** Google の初期化時に登録した通知先へ渡される認証応答。 */ response: {
    /** ログイン成功時にブラウザー側へ通知するIDトークン。 */
    credential: string
  }) => void) | undefined
  vi.stubGlobal('google', {
    /** テストで用意する Google Identity Services の API。 */
    accounts: {
      /** 初期化とボタン描画を提供する Google の ID API。 */
      id: {
      /** 認証結果の通知先を受け取る Google API の代役。 */
      initialize: ({ callback }: {
        /** Googleボタンの操作で資格情報を受け取る、アプリからの通知先。 */
        callback: (/** Google の初期化時に登録した通知先へ渡される認証応答。 */ response: {
          /** クリック時にテストから渡すIDトークン。 */
          credential: string
        }) => void
      }) => {
        receiveCredential = callback
      },
      /** 指定要素への Google ログインボタン描画を再現する。 */
      renderButton: (
        /** Google のログインボタンを取り付ける DOM 要素。 */
        container: HTMLElement
      ) => {
        /** テスト上でGoogleログインを操作し、初期化時の通知先に資格情報を渡すボタン。 */
        const button = document.createElement('button')
        button.textContent = 'Googleアカウントでログイン'
        button.onclick = () => receiveCredential?.({ credential })
        container.appendChild(button)
      },
    }
    },
  })
}
