import { constants as HttpStatus } from 'node:http2'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi } from 'vitest'
import App from '../../../../src/frontends/typescript/react/src/App'
import { createGoogleSignInButtonMock } from './test/createGoogleSignInButtonMock'
import { AuthenticationRequiredError } from '../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import type { ProjectGateway } from '../../../../src/frontends/typescript/react/src/presentation/projects/projectGateway'
import type { TimeRecordGateway } from '../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'
import { createProjectGatewayStubWith } from './test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'
import { createProjectApiClient } from '../../../../src/frontends/typescript/react/src/infrastructure/projects/projectApiClient'
import { createTimeRecordApiClient } from '../../../../src/frontends/typescript/react/src/infrastructure/timeRecords/timeRecordApiClient'
import { setupFetchMock } from './infrastructure/fetchMock'
import { readFetchRequest } from './infrastructure/httpRequest'

describe('開発プロジェクトを取得できる利用者', () => {
  /** 通常の一覧応答に含めるプロジェクト。 */
  let 開発: Project

  beforeEach(() => {
    開発 = new Project('開発')
  })

  it('ログインした利用者のプロジェクト一覧がタブに表示されます', async () => {
    /** 一覧取得とログインで対応を照合する認証結果。 */
    const 認証結果 = 'account-token'
    const ログインする = arrangeAppWithProjects(認証結果, [開発])

    ログインする(認証結果)

    ;(await screen.findByRole('tab', { name: '開発' })).should.toBeInTheDocument()
  })
})

it('プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します', async () => {
  /** 一覧取得が通信エラーになる利用者でログインする操作。 */
  const ログインする = arrangeAppWithFailedList(new Error('通信失敗'))

  ログインする()

  ;(await screen.findByRole('alert')).should.toHaveTextContent('プロジェクト一覧を確認できません')
})

it('プロジェクト一覧の取得で認証を確認できないと再ログインを案内します', async () => {
  /** 一覧取得で認証を拒否される利用者としてログインする操作。 */
  const ログインする = arrangeAppWithFailedList(new AuthenticationRequiredError())

  ログインする()

  ;(await screen.findByRole('alert')).should.toHaveTextContent('もう一度Googleでログインしてください')
  screen.getByRole('button', { name: 'Googleでログイン' }).should.toBeInTheDocument()
})

it('ログアウトした利用者の遅い一覧応答は再ログイン後のタブに混ざりません', async () => {
  /** 一覧応答が再ログイン後まで保留される利用者の資格情報。 */
  const 前の認証結果 = 'previous-token'
  /** 異なるセッションの応答順を操作するためのログインと待機・完了操作。 */
  const { ログインする, 前の一覧要求を待つ, 前の応答を返す } =
    arrangeAppWithPendingList(前の認証結果, [new Project('今の一覧')])
  ログインする(前の認証結果)
  await 前の一覧要求を待つ(1)
  fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
  ログインする('next-token')
  await screen.findByRole('tab', { name: '今の一覧' })

  await 前の応答を返す([new Project('前の一覧')])

  screen.getAllByRole('tab').map(
    /** @param tab 表示名や選択状態を確認するタブ要素。 */
    tab => tab.textContent).should.deep.equal(['未指定', '今の一覧'])
})

describe('通信クライアントで本人情報を取得する画面', () => {
  /** 本人情報の取得要求を観測し、応答を差し替えます。 */
  const http = setupFetchMock()

  it('ログインすると本人情報のプロジェクトがタブに表示され旧一覧APIは呼び出しません', async () => {
    /** 本人情報を通信クライアントで取得するログイン操作。 */
    const ログインする = arrangeSignInApp(createProjectApiClient)
    http.arrangeNextJsonResponse({
      projects: [{ id: 'development', name: '開発' }, { id: 'research', name: '調査' }],
    })

    ログインする()

    await waitFor(() => screen.getAllByRole('tab').map(
      /** @param tab 表示名を確認するタブ要素。 */
      tab => tab.textContent).should.deep.equal(['未指定', '開発', '調査']))
    /** ログイン後に送信された要求の検証用履歴。 */
    const requests = http.request.mock.calls.map(readFetchRequest)
    requests
      .map(({ url, method, authorization }) => ({ url, method, authorization })).should.deep.include({
      /** 本人情報を取得する URL。 */
      url: '/api/me',
      /** 本人情報の取得に使う HTTP メソッド。 */
      method: 'GET',
      /** ログイン時の認証情報を含むヘッダー。 */
      authorization: 'Bearer google-id-token',
    })
    requests
      .filter(({ url, method }) => url === '/api/projects' && method === 'GET').should.have.length(0)
  })
})

describe('ログイン後に両方の通信クライアントで一覧を取得する画面', () => {
  /** 一覧と開始のHTTP要求を外部へ送らず、各ケースの応答に差し替えます。 */
  const http = setupFetchMock()

  describe('プロジェクト一覧と照合する記録一覧の通信', () => {
    /** 最初の所属付き記録の識別子。 */
    const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
    /** 二件目の所属付き記録の識別子。 */
    const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
    /** 所属が明示的にnullの記録の識別子。 */
    const nullの記録ID = '019cdeac-b600-7000-8000-000000000003'
    /** 所属の項目がない記録の識別子。 */
    const 省略した記録ID = '019cdeac-b600-7000-8000-000000000004'

    // 07-通信-02 取得済みのプロジェクトと横断一覧の照合は未検証です。Reactで所属の識別子と名前を復元するときに解除します。
    it.skip('一覧JSONのprojectIdで取得済みプロジェクトの識別子と名前を復元しnullと省略は未指定になります', async () => {
      const { ログインする, 一覧応答を待つ } = arrangeRecordList('research', 'development')

      ログインする()
      const { 取得結果 } = await 一覧応答を待つ()

      ;(await 取得結果).map(({ id, project }) => ({ id, project })).should.have.deep.members([
        { id: 記録ID, project: new Project('調査', 'research') },
        { id: 次の記録ID, project: new Project('開発', 'development') },
        { id: nullの記録ID, project: undefined },
        { id: 省略した記録ID, project: undefined },
      ])
    })

    // 07-通信-09 未知の所属に対する処理は未検証です。Reactで未知のprojectIdを含む一覧全体を取得失敗にするときに解除します。
    it.skip('一覧JSONに既知と未知のprojectIdが混在すると一覧全体の取得に失敗します', async () => {
      const { ログインする, 一覧応答を待つ } = arrangeRecordList('development', 'unknown')

      ログインする()
      const { 取得結果 } = await 一覧応答を待つ()

      await 取得結果.should.rejects.toThrow()
      await 取得結果.should.rejects.not.toThrow(AuthenticationRequiredError)
    })

    /**
     * 開発、調査の一覧と、二つの所属、null、項目省略を含む記録一覧を返し、記録クライアントの戻り値を観測します。
     * @param firstProjectId 一件目の記録の所属先。
     * @param secondProjectId 二件目の記録の所属先。
     * @returns ログイン操作と、両方の一覧取得を確認して実際の記録取得結果を受け取る操作。
     */
    function arrangeRecordList(firstProjectId: string, secondProjectId: string) {
      const timeRecords = createTimeRecordApiClient('google-id-token')
      const 記録一覧の取得 = vi.spyOn(timeRecords, 'getTimeRecords')
      const 終了済み = { startedAt: '2026-08-01T09:00:00Z', endedAt: '2026-08-01T10:30:00Z' }
      const ログインする = arrangeSignInWithApiClients([
        { ...終了済み, id: 記録ID, projectId: firstProjectId },
        { ...終了済み, id: 次の記録ID, projectId: secondProjectId },
        { ...終了済み, id: nullの記録ID, projectId: null },
        { ...終了済み, id: 省略した記録ID },
      ], () => timeRecords)

      /**
       * プロジェクト一覧が反映され、横断一覧の要求が送られたことを確かめます。
       * @returns 記録クライアントが返した成功または失敗のPromiseを包むオブジェクト。
       * @throws Error 記録一覧の取得がPromiseを返さなかった場合。
       */
      async function 一覧応答を待つ() {
        await screen.findByRole('tab', { name: /調査/ })
        await waitFor(() => http.request.should.have.callCount(2))
        http.request.mock.calls.map(readFetchRequest).map(({ url, method }) => ({ url, method })).should.have.deep.members([
          { url: '/api/projects', method: 'GET' },
          { url: '/api/time-records', method: 'GET' },
        ])
        記録一覧の取得.should.have.callCount(1)
        const [呼び出し] = 記録一覧の取得.mock.results
        if (呼び出し.type !== 'return') throw new Error('記録一覧の取得がPromiseを返しませんでした。')
        return { 取得結果: 呼び出し.value }
      }

      return { ログインする, 一覧応答を待つ }
    }
  })

  // 07-接続-06 一覧の所属と画面の接続は未検証です。Reactの通信クライアントを通したタブ別表示を確認するときに解除します。
  it.skip('ログイン後にタブを選ぶと一覧のprojectIdが選んだプロジェクトと一致する記録だけが表示されます', async () => {
    const 調査の開始時刻 = '2026-08-01T10:30:00.000Z'
    // プロジェクト一覧の「開発、調査」と逆の順で記録を返します。
    const ログインする = arrangeProjectRecords('research', 'development', 調査の開始時刻)

    ログインする()
    fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

    const list = await screen.findByRole('list', { name: '作業記録一覧' })
    await waitFor(() => Array.from(list.querySelectorAll('li time'), it => it.getAttribute('datetime'))
      .should.deep.equal([調査の開始時刻]))
  })

  /**
   * 指定した順で二件の記録を返し、未指定の記録も含めます。
   * @param firstProjectId 一件目の記録の所属先。
   * @param secondProjectId 二件目の記録の所属先。
   * @param researchStart 選択した調査タブの一覧で他の二件と区別する開始時刻。
   * @returns 初回の一覧取得を開始するログイン操作。
   */
  function arrangeProjectRecords(firstProjectId: string, secondProjectId: string, researchStart: string) {
    return arrangeSignInWithApiClients([
      { id: '019cdeac-b600-7000-8000-000000000003', startedAt: researchStart, endedAt: null, projectId: firstProjectId },
      { id: '019cdeac-b600-7000-8000-000000000002', startedAt: '2026-08-01T09:00:00Z', endedAt: null, projectId: secondProjectId },
      { id: '019cdeac-b600-7000-8000-000000000001', startedAt: '2026-08-01T08:00:00Z', endedAt: null },
    ])
  }

  // 07-接続-08 タブからの開始要求は未検証です。Reactの開始ボタンから送るJSONの所属を確認するときに解除します。
  it.skip('プロジェクトタブで記録を開始すると選んだ識別子をJSONで送ります', async () => {
    const ログインする = arrangeSignInWithApiClients([])
    ログインする()
    fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))
    const 開始ボタン = await screen.findByRole('button', { name: '記録を開始' })
    await waitFor(() => 開始ボタン.should.toBeEnabled())
    arrangeStartResponse()

    fireEvent.click(開始ボタン)

    await waitFor(() => http.request.should.have.callCount(1))
    const request = readFetchRequest(http.request.mock.calls[0])
    request.should.include({
      url: '/api/time-records/start', method: 'POST', authorization: 'Bearer google-id-token', contentType: 'application/json',
    })
    JSON.parse(String(request.body)).should.deep.equal({ projectId: 'research' })
  })

  /** 一覧取得後の要求だけを観測し、調査プロジェクトで開始した記録を返します。 */
  function arrangeStartResponse() {
    http.request.mockClear()
    http.arrangeNextJsonResponse({
      id: '019cdeac-b600-7000-8000-000000000004', startedAt: '2026-08-01T11:00:00Z', endedAt: null, projectId: 'research',
    }, HttpStatus.HTTP_STATUS_CREATED)
  }

  /**
   * 開発と調査の一覧、記録一覧をそれぞれの通信クライアントで取得できる画面を用意します。
   * @param records 記録一覧APIが返す、所属と時刻を含むJSONの各要素。
   * @param createTimeRecords 記録一覧の戻り値を観測するときに指定する通信クライアントの生成元。
   * @returns 初回の一覧取得を開始するログイン操作。
   */
  function arrangeSignInWithApiClients(records: readonly object[], createTimeRecords = createTimeRecordApiClient) {
    http.request.mockImplementation(async url => {
      switch (url) {
        case '/api/projects':
          return Response.json([{ id: 'development', name: '開発' }, { id: 'research', name: '調査' }])
        case '/api/time-records':
          return Response.json(records)
        default:
          throw new Error('一覧以外の要求を受け取りました。')
      }
    })
    return arrangeSignInApp(createProjectApiClient, createTimeRecords)
  }
})

/**
 * 指定トークンの場合だけ指定した一覧を取得できる画面を用意します。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @param projects 対象の利用者に属するプロジェクトの一覧。
 * @returns 画面へ指定した認証結果を通知するログイン操作。描画済みのログイン入口で使用し、省略時は既定のテスト用資格情報を通知します。
 */
function arrangeAppWithProjects(token: string, projects: readonly Project[]) {
  return arrangeSignInApp(/** @param 認証結果 ログイン操作から渡された ID トークン。 */ 認証結果 =>
    createProjectGatewayStubWith({ getProjects: async () => 認証結果 === token ? projects : [] }),
  )
}

/**
 * 指定の資格情報に対する一覧応答が保留され、他の資格情報には一覧がすぐ返るログイン画面を用意します。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @param nextProjects 後からログインした利用者の要求に返すプロジェクト一覧。
 * @returns ログイン操作、古い一覧要求の到着確認、保留応答を完了する操作。
 */
function arrangeAppWithPendingList(token: string, nextProjects: readonly Project[]) {
  /** 前の利用者に返す一覧と、その到着時点を制御する Promise。 */
  const 応答 = Promise.withResolvers<readonly Project[]>()
  /** 応答を保留した一覧の要求回数を記録するモック。 */
  const 一覧を取得する = vi.fn(() => 応答.promise)
  /** 資格情報に応じて古い接続先か新しい接続先で画面を開く操作。 */
  const ログインする = arrangeSignInApp(/** @param 認証結果 ログイン操作から渡された ID トークン。 */ 認証結果 =>
    createProjectGatewayStubWith({ getProjects: 認証結果 === token ? 一覧を取得する : async () => nextProjects }),
  )
  /**
   * 前の資格情報で指定回数だけ一覧が要求されるまで待ちます。
   * @param 回数 待ち合わせる一覧取得の呼び出し回数。
   * @returns 指定回数の要求が観測されるまでの待機処理。
   */
  const 前の一覧要求を待つ = (回数: number) => waitFor(() => 一覧を取得する.should.have.callCount(回数))
  /**
   * 前のセッションへの保留応答を指定の一覧で完了させます。
   * @param 一覧 保留していた要求への応答として返すプロジェクト一覧。
   * @returns 応答に伴うReactの更新を含む待機処理。
   */
  const 前の応答を返す = (一覧: readonly Project[]) => act(async () => 応答.resolve(一覧))
  return {
    /** 指定した ID トークンの受け取りを画面に通知する。 */
    ログインする,
    /** 前の利用者の一覧要求が指定回数発生するまで待つ。 */
    前の一覧要求を待つ,
    /** 保留中の一覧要求に前の利用者のプロジェクトを返す。 */
    前の応答を返す
  }
}

/**
 * 一覧取得が指定した例外で失敗するログイン画面を用意します。
 * @param error プロジェクト操作が失敗したときに受け取る例外。
 * @returns 一覧取得に失敗するセッションを開始するログイン操作。
 */
function arrangeAppWithFailedList(error: Error) {
  return arrangeSignInApp(() => createProjectGatewayStubWith({ getProjects: vi.fn().mockRejectedValue(error) }))
}

/**
 * 指定のプロジェクトサービスと記録サービスを利用する、ログイン前の画面を用意します。
 * @param createProjects 受け取った ID トークンに対応するプロジェクトサービスを作る関数。
 * @param createTimeRecords 記録サービスを作る関数。省略すると空の一覧を返す代役を使います。
 * @returns 描画済みのログイン入口へ認証結果を通知する操作。トークンを省略した場合は既定のテスト用資格情報を通知します。
 */
function arrangeSignInApp(
  createProjects: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => ProjectGateway,
  createTimeRecords: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => TimeRecordGateway =
    () => createTimeRecordGatewayStub(),
) {
  /** ログイン入口の描画と認証結果の通知に使う代役。 */
  const google = createGoogleSignInButtonMock()
  render(
    <App
      health={{ checkHealth: async () => true }}
      createTimeRecords={createTimeRecords}
      createProjects={createProjects}
      renderGoogleButton={google.renderGoogleButton}
    />,
  )
  return (/** 認証結果として Google から受け取る ID トークン。 */ token = 'google-id-token') => {
    google.notifyCredential(token)
  }
}
