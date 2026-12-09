import { act, fireEvent, screen, waitFor } from '@testing-library/react'
import type { Root } from 'react-dom/client'
import { afterEach, describe, it, vi, type Mock } from 'vitest'

/** 実際の通常起動が作成したReactルート。テスト終了時にアンマウントします。 */
let root: Root | undefined

vi.mock('react-dom/client', async (
  /** 代役を適用する前の実際のReact DOMモジュールを読み込む関数。 */
  importOriginal
) => {
  /** 通常起動で使う実際のReact DOMの実装。 */
  const actual = await importOriginal<typeof import('react-dom/client')>()
  return {
    ...actual,
    /**
     * 実際の起動処理で生成したルートを後始末のために記録します。
     * @returns 実際の起動で作られ、テスト終了時に破棄できるReactルート。
     */
    createRoot: (
      /** 通常起動からReact DOMへ渡されたルート生成の引数。 */
      ...args: Parameters<typeof actual.createRoot>
    ) => {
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
 * 正常なAPI応答と指定のログイン結果を持つ、通常起動済みの画面を用意します。
 * 起動モジュールがまだ評価されていないテストで利用します。
 * @param credentials ログインごとに通知する資格情報。
 * @returns 通常起動がAPIに送った要求を観測するfetchの代役。
 */
async function startAppWithGoogleSignIn(credentials: string[]) {
  stubGoogleSignIn(credentials)
  /** 起動時の各APIに正常応答を返し、要求内容を観測できるfetch。 */
  const fetchMock = vi.fn<typeof fetch>(respondToStartupRequest)
  vi.stubGlobal('fetch', fetchMock)
  document.body.innerHTML = '<div id="root"></div>'
  await act(async () => { await import('../../../../src/frontends/typescript/react/src/main') })
  return fetchMock
}

/**
 * 通常起動とログイン後の一覧取得で使う各APIの正常応答を返します。
 * @param input fetchに渡されるAPIの要求先。
 * @returns 対応するAPIが返す正常なJSONのHTTP応答。
 * @throws Error 通常起動のテストで準備されていないAPIが要求された場合。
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
 * @returns 記録一覧への要求で使った認証ヘッダーの値を要求順に並べた配列。
 */
function getTimeRecordAuthorizations(fetchMock: Mock<typeof fetch>) {
  return fetchMock.mock.calls
    .filter(([url]) => url === '/api/time-records')
    .map(([, options]) => new Headers(options?.headers).get('Authorization'))
}

/**
 * 実際のGoogle SDKを使用せず、ログインボタンを押すたびに指定順の資格情報が通知される状態を用意します。
 * @param credentials ログインごとに順番に通知する Google ID トークン。
 */
function stubGoogleSignIn(credentials: string[]) {
  /** 次のログインで順番に通知するトークンの位置。 */
  let index = 0
  /** Google SDKの初期化時に登録され、ボタンクリックで呼び出される認証通知先。 */
  let receiveCredential: ((
    /** ログインに対応するGoogle SDKの認証応答。 */
    response: {
      /** 現在のログインで通知するIDトークン。 */
      credential: string,
      /** 描画したボタンと応答を対応付ける状態値。 */
      state?: string
    }
  ) => void) | undefined
  vi.stubGlobal('google', {
    /** Google Identity Servicesの代役。 */
    accounts: {
      /** 初期化と標準ボタン描画を受け付けるID API。 */
      id: {
        /**
         * ログイン成功時に資格情報を受け取る通知先を指定します。
         * @param options SDKの初期化時に指定された認証結果の通知先を含む設定。
         */
        initialize: ({ callback }: {
          /** SDKに登録する認証結果の通知先。 */
          callback: (
            /** 描画したボタンに対応するGoogle SDKの認証応答。 */
            response: {
              /** 現在のログインで通知するIDトークン。 */
              credential: string,
              /** 描画したボタンと認証応答を対応付ける状態値。 */
              state?: string
            }
          ) => void
        }) => {
          receiveCredential = callback
        },
        /** 描画したボタンから、そのログインに対応する認証応答を発生させます。 */
        renderButton: (
          /** ボタンを取り付けるDOM要素。 */
          container: HTMLElement,
          /** Google SDKへ渡されたボタンの描画設定。 */
          options: {
            /** 現在のボタンに対応する認証応答を識別する値。 */
            state?: string
          }
        ) => {
          /** 利用者のログイン操作を再現するクリック可能なボタン。 */
          const button = document.createElement('button')
          button.textContent = 'Googleアカウントでログイン'
          button.onclick = () => receiveCredential?.({ credential: credentials[index++], state: options.state })
          container.appendChild(button)
        },
      }
    },
  })
}
