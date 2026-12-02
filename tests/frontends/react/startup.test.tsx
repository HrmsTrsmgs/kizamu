import { act, fireEvent, screen, waitFor } from '@testing-library/react'
import type { Root } from 'react-dom/client'
import { afterEach, describe, it, vi, type Mock } from 'vitest'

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
    /** 通常起動時の各APIへの要求を観測する代役。 */
    const fetchMock = await startAppWithGoogleSignIn(['google-id-token', 'next-id-token'])

    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => getTimeRecordAuthorizations(fetchMock).should.include('Bearer google-id-token'))

    fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Googleアカウントでログイン' }))

    await waitFor(() => getTimeRecordAuthorizations(fetchMock).should.include('Bearer next-id-token'))
  })
})

/**
 * 正常なAPI応答とGoogleログインの代役を用意して、実際の画面初期化を実行します。
 * @param credentials ログインごとに通知する資格情報。
 */
async function startAppWithGoogleSignIn(credentials: string[]) {
  stubGoogleSignIn(credentials)
  /** 起動時の各APIに正常応答を返し、要求内容を観測できるfetch。 */
  const fetchMock = vi.fn<typeof fetch>(respondToStartupRequest)
  vi.stubGlobal('fetch', fetchMock)
  document.body.innerHTML = '<div id="root"></div>'
  await act(async () => { await import('../../../src/frontends/react/src/main') })
  return fetchMock
}

/**
 * 通常起動とログイン後の一覧取得で使う各APIの正常応答を返します。
 * @param input fetchに渡されるAPIの要求先。
 */
async function respondToStartupRequest(input: Parameters<typeof fetch>[0]): Promise<Response> {
  switch (input) {
    case '/api/health':
      return Response.json({ status: 'ok' })
    case '/api/time-records':
    case '/api/projects':
      return Response.json([])
    default:
      throw new Error(`未準備のAPIへの要求: ${input}`)
  }
}

/**
 * 記録一覧への要求履歴から認証ヘッダーを取得します。
 * @param fetchMock 通常起動から送られたHTTP要求を記録する代役。
 */
function getTimeRecordAuthorizations(fetchMock: Mock<typeof fetch>) {
  return fetchMock.mock.calls
    .filter(([url]) => url === '/api/time-records')
    .map(([, options]) => new Headers(options?.headers).get('Authorization'))
}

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
