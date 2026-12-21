import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../../should.mjs'
import App from '../../../../src/frontends/typescript/react/src/App'
import { createProjectApiClient } from '../../../../src/frontends/typescript/react/src/infrastructure/projects/projectApiClient'
import type { ProjectGateway } from '../../../../src/frontends/typescript/react/src/presentation/projects/projectGateway'
import type { TimeRecordGateway } from '../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'
import { setupFetchMock } from './infrastructure/fetchMock'
import { readFetchRequest } from './infrastructure/httpRequest'
import { createGoogleSignInButtonMock } from './test/createGoogleSignInButtonMock'
import { createProjectGatewayStubWith } from './test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'

/** 管理操作の対象となるプロジェクト。 */
const 開発 = new Project('開発', 'development')
/** 開発以外にも登録されているプロジェクト。 */
const 調査 = new Project('調査', 'research')

describe('プロジェクト管理の名前変更', () => {
  /** 選んだプロジェクトと入力名が渡されたことを観測する窓口。 */
  let 名前変更要求: Mock<ProjectGateway['renameProject']>

  beforeEach(async () => {
    名前変更要求 = vi.fn<ProjectGateway['renameProject']>().mockResolvedValue(undefined)
    await arrangeProjectManagementApp(
      () => createProjectGatewayStubWith({
        getProjects: async () => [調査, 開発],
        renameProject: 名前変更要求,
      }),
      () => createTimeRecordGatewayStub(),
    )
  })

  it('管理画面で名前を変更すると選んだプロジェクトと新しい名前で変更を要求します', async () => {
    await ボタンを押す('プロジェクト管理')
    await ボタンを押す('開発の名前を変更')
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: '製品開発' } })

    await ボタンを押す('保存')

    await waitFor(() => 名前変更要求.mock.calls.should.toStrictEqual([[開発, '製品開発']]))
  })

  // 06-画面-14 名前変更の対象を選ぶ前の表示が未検証です。対象未選択時の非表示接続を独立して確認する工程で解除します。
  it.skip('管理一覧を開いて名前変更の対象を選ぶ前は名前変更欄が表示されません', async () => {
    await ボタンを押す('プロジェクト管理')
    screen.getByRole('region', { name: 'プロジェクト管理' }).should.toBeInTheDocument()

    should.not.exist(screen.queryByRole('dialog', { name: 'プロジェクトの名前を変更' }))
  })

  // 06-画面-15 名前変更対象の切替と入力欄の表示の接続が未検証です。対象切替の状態契約を直接検証した後に画面の接続を確認する工程で解除します。
  it.skip('名前変更ダイアログを開いたまま別のプロジェクトを選ぶとその現在名が入力欄に表示されます', async () => {
    await ボタンを押す('プロジェクト管理')
    await ボタンを押す('開発の名前を変更')
    screen.getByRole('dialog', { name: 'プロジェクトの名前を変更' }).should.toBeInTheDocument()

    await ボタンを押す('調査の名前を変更')

    within(screen.getByRole('dialog', { name: 'プロジェクトの名前を変更' }))
      .getByRole('textbox', { name: 'プロジェクト名' }).should.toHaveValue('調査')
  })

  // 06-画面-19 名前変更の対象を切り替えた後の保存操作と変更要求の接続が未検証です。対象切替後の状態と保存要求の直接契約を確認した後、画面からの接続を検証する工程で解除します。
  it.skip('管理画面で名前変更の対象を切り替えて保存すると切り替え先と新しく入力した名前で変更を要求します', async () => {
    await ボタンを押す('プロジェクト管理')
    await ボタンを押す('開発の名前を変更')
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: '製品開発' } })
    await ボタンを押す('調査の名前を変更')
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: '市場調査' } })

    await ボタンを押す('保存')

    await waitFor(() => 名前変更要求.mock.calls.should.toStrictEqual([[調査, '市場調査']]))
  })

  // 06-画面-17 名前変更中の記録操作との接続が未検証です。編集中も記録を開始できることを独立して確認する工程で解除します。
  it.skip('プロジェクト名を編集中も記録を開始できます', async () => {
    fireEvent.click(screen.getByRole('tab', { name: '未指定' }))
    await ボタンを押す('プロジェクト管理')
    await ボタンを押す('開発の名前を変更')
    fireEvent.change(within(screen.getByRole('dialog', { name: 'プロジェクトの名前を変更' })).getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: '製品開発' } })

    /** 記録先が未指定のまま選択されている記録操作欄。 */
    const 記録欄 = within(screen.getByRole('tabpanel', { name: '未指定' }))
    await waitFor(() => 記録欄.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())

    fireEvent.click(記録欄.getByRole('button', { name: '記録を開始' }))

    ;(await 記録欄.findByRole('button', { name: '記録を終了' })).should.toBeInTheDocument()
  })
})

describe('プロジェクト管理の接続', () => {
  /** 各ケースで個別に観測するプロジェクトAPIへの通信。 */
  const http = setupFetchMock()

  /** 記録画面の開始ボタンから渡されたプロジェクトを確認する窓口。 */
  let 開始要求: Mock<ReturnType<typeof createTimeRecordGatewayStub>['startTimeRecord']>

  beforeEach(async () => {
    開始要求 = vi.fn(createTimeRecordGatewayStub().startTimeRecord)
    arrangeProjectResponses()
    await arrangeProjectManagementApp(
      createProjectApiClient,
      () => createTimeRecordGatewayStub({ startTimeRecord: 開始要求 }),
    )
  })

  // 06-画面-04 管理画面のアーカイブは未実装です。選んだ対象へのアーカイブ要求を確認するRedで解除します。
  it.skip('管理画面でアーカイブを選ぶとそのプロジェクトのアーカイブを要求します', async () => {
    await ボタンを押す('プロジェクト管理')

    await ボタンを押す('開発をアーカイブ')

    const request = await 変更要求を取得する()
    request.method.should.equal('POST')
    request.url.should.equal('/api/projects/development/archive')
  })

  // 06-画面-12 開始候補への反映は未実装です。プロジェクト別の記録開始とアーカイブの接続後に候補を確認するRedで解除します。
  it.skip('開発をアーカイブすると新規記録の候補から開発が外れ調査で記録を開始できます', async () => {
    arrangeFor開発をアーカイブすると新規記録の候補から開発が外れ調査で記録を開始できます()
    新規記録の候補().should.deep.equal(['開発', '調査'])
    fireEvent.click(screen.getByRole('tab', { name: /開発/ }))
    await waitFor(() => should.exist(操作できる開始ボタン('開発')))

    await ボタンを押す('プロジェクト管理')
    await ボタンを押す('開発をアーカイブ')
    const request = await 変更要求を取得する()
    request.should.include({ method: 'POST', url: '/api/projects/development/archive' })

    await waitFor(() => should.not.exist(操作できる開始ボタン('開発')))
    新規記録の候補().should.deep.equal(['調査'])
    fireEvent.click(screen.getByRole('tab', { name: /調査/ }))
    await ボタンを押す('記録を開始')
    await waitFor(() => 開始要求.mock.calls.should.deep.equal([[調査]]))
  })

  /** 調査で新規記録を開始するとそのプロジェクトで進行中の記録が返るようにします。 */
  function arrangeFor開発をアーカイブすると新規記録の候補から開発が外れ調査で記録を開始できます() {
    開始要求.mockResolvedValue(new TimeRecord('record', Temporal.Instant.from('2026-08-01T09:00:00Z'), null, 調査))
  }

  /**
   * 登録済みのタブを選んで、画面から記録を開始できるプロジェクトだけを調べます。
   * @returns 過去の閲覧用タブが残っている場合も、開始ボタンを操作できるプロジェクト名だけを返します。
   */
  function 新規記録の候補() {
    const candidates: string[] = []
    for (const name of ['開発', '調査']) {
      const tab = screen.queryByRole('tab', { name: new RegExp(name) })
      if (!tab) continue

      fireEvent.click(tab)
      if (操作できる開始ボタン(name)) candidates.push(name)
    }
    return candidates
  }

  /**
   * タブを切り替えず、指定したプロジェクトの表示領域から操作可能な開始ボタンを探します。
   * @param name 記録先のプロジェクト名。
   * @returns 指定したプロジェクトで開始できる場合はそのボタン、それ以外はnull。
   */
  function 操作できる開始ボタン(name: string) {
    const panel = screen.queryByRole('tabpanel', { name: new RegExp(name) })
    const start = panel && within(panel).queryByRole('button', { name: '記録を開始' })
    return start && !start.matches(':disabled, [aria-disabled=true]') ? start : null
  }

  /**
   * プロジェクト一覧取得と区別して一件の変更要求が届くのを待ちます。
   * @returns 実際に送信された変更要求の内容を返す待機処理。
   */
  function 変更要求を取得する() {
    return waitFor(() => {
      const requests = http.request.mock.calls.map(readFetchRequest).filter(it => it.method !== 'GET')
      requests.should.have.length(1)
      return requests[0]
    })
  }

  /** 開発と調査を一覧に用意し、開発のアーカイブが成功した後の再取得には調査だけを返します。 */
  function arrangeProjectResponses() {
    let archived = false
    http.request.mockImplementation(async (url, init) => {
      if (url === '/api/projects' && (init?.method ?? 'GET') === 'GET') {
        return Response.json(archived ? [調査] : [調査, 開発])
      }
      if (url === '/api/projects/development/archive' && init?.method === 'POST') archived = true
      return new Response(null, { status: 204 })
    })
  }
})

/**
 * 指定された接続先を利用するログイン済みの記録画面を用意します。
 * @param createProjects ログイン結果に対応するプロジェクト通信を作る処理。
 * @param createTimeRecords ログイン結果に対応する記録通信を作る処理。
 * @returns ログインし、開発プロジェクトのタブが表示されるまでの待機処理。
 */
async function arrangeProjectManagementApp(
  createProjects: (token: string) => ProjectGateway,
  createTimeRecords: (token: string) => TimeRecordGateway,
) {
  /** ログイン入口へ認証結果を通知するためのGoogleボタンの代役。 */
  const google = createGoogleSignInButtonMock()
  render(
    <App
      health={{ checkHealth: async () => true }}
      createProjects={createProjects}
      createTimeRecords={createTimeRecords}
      renderGoogleButton={google.renderGoogleButton}
    />,
  )
  google.notifyCredential('google-id-token')
  await screen.findByRole('tab', { name: /開発/ })
}

/**
 * 利用者が指定されたボタンをクリックします。
 * @param name 画面で操作するボタンの名前。
 * @returns ボタンが表示され、クリックイベントを通知するまでの待機処理。
 */
async function ボタンを押す(name: string) {
  fireEvent.click(await screen.findByRole('button', { name }))
}
