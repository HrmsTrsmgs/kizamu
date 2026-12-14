import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../../should.mjs'
import App from '../../../../src/frontends/typescript/react/src/App'
import { createProjectApiClient } from '../../../../src/frontends/typescript/react/src/infrastructure/projects/projectApiClient'
import { setupFetchMock } from './infrastructure/fetchMock'
import { readFetchRequest } from './infrastructure/httpRequest'
import { createGoogleSignInButtonMock } from './test/createGoogleSignInButtonMock'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'

describe('プロジェクト管理の接続', () => {
  /** 各ケースで個別に観測するプロジェクトAPIへの通信。 */
  const http = setupFetchMock()
  /** アーカイブ後も記録先として使えるプロジェクト。 */
  const 調査 = new Project('調査', 'research')
  /** 記録画面の開始ボタンから渡されたプロジェクトを確認する窓口。 */
  let 開始要求: Mock<ReturnType<typeof createTimeRecordGatewayStub>['startTimeRecord']>

  beforeEach(async () => {
    開始要求 = vi.fn(createTimeRecordGatewayStub().startTimeRecord)
    arrangeProjectResponses()
    const google = createGoogleSignInButtonMock()
    render(
      <App
        health={{ checkHealth: async () => true }}
        createProjects={createProjectApiClient}
        createTimeRecords={() => createTimeRecordGatewayStub({ startTimeRecord: 開始要求 })}
        renderGoogleButton={google.renderGoogleButton}
      />,
    )
    google.notifyCredential('google-id-token')
    await screen.findByRole('tab', { name: /開発/ })
  })

  // 06-画面-02 管理画面の名前変更は未実装です。フォームから名前変更APIへの接続を確認するRedで解除します。
  it.skip('管理画面で名前を変更すると選んだプロジェクトへ新しい名前をJSONで送ります', async () => {
    await ボタンを押す('プロジェクト管理')
    await ボタンを押す('開発の名前を変更')
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: '製品開発' } })

    await ボタンを押す('保存')

    const request = await 変更要求を取得する()
    request.method.should.equal('PATCH')
    request.url.should.equal('/api/projects/development')
    JSON.parse(String(request.body)).should.have.property('name', '製品開発')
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
   * 利用者が指定されたボタンをクリックします。
   * @param name 画面で操作するボタンの名前。
   * @returns ボタンが表示され、クリックイベントを通知するまでの待機処理。
   */
  async function ボタンを押す(name: string) {
    fireEvent.click(await screen.findByRole('button', { name }))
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
        const 開発 = { id: 'development', name: '開発' }
        return Response.json(archived ? [調査] : [調査, 開発])
      }
      if (url === '/api/projects/development/archive' && init?.method === 'POST') archived = true
      return new Response(null, { status: 204 })
    })
  }
})
