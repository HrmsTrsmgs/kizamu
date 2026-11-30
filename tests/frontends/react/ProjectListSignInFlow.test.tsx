import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { it, vi } from 'vitest'
import App from '../../../src/frontends/react/src/App'
import type { RenderGoogleButton } from '../../../src/frontends/react/src/components/authentication/GoogleSignInButton'
import { AuthenticationRequiredError } from '../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import type { ProjectGateway } from '../../../src/frontends/react/src/presentation/projects/projectGateway'
import { createProjectGatewayStub } from './test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'
import { deferred } from './test/deferred'

// 01-画面-02 ログイン後の取得は未接続。Reactのタブに本人の一覧を表示するRedで解除します。
it.skip('01-画面-02 ログインした利用者のプロジェクト一覧がタブに表示されます', async () => {
  const ログインする = ログイン画面を表示する(token => ({
    ...createProjectGatewayStub(),
    getProjects: async () => token === 'account-token' ? [new Project('開発')] : [],
  }))

  ログインする('account-token')

  const tab = await screen.findByRole('tab', { name: '開発' })
  tab.should.toBeInTheDocument()
})

// 01-画面-04 一覧の失敗通知は未実装。Reactで一覧を確認できないことを知らせるRedで解除します。
it.skip('01-画面-04 プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します', async () => {
  const ログインする = 一覧取得が失敗する画面を表示する(new Error('通信失敗'))

  ログインする()

  const alert = await screen.findByRole('alert')
  alert.should.toHaveTextContent(/プロジェクト.*一覧/)
})

// 01-画面-06 一覧取得時の認証切れは未接続。Reactで再ログインへ戻すRedで解除します。
it.skip('01-画面-06 プロジェクト一覧の取得で認証を確認できないと再ログインを案内します', async () => {
  const ログインする = 一覧取得が失敗する画面を表示する(new AuthenticationRequiredError())

  ログインする()

  const alert = await screen.findByRole('alert')
  alert.should.toHaveTextContent('もう一度Googleでログインしてください')
  screen.getByRole('button', { name: 'Googleでログイン' }).should.toBeInTheDocument()
})

// 01-画面-08 一覧の初回取得は未接続。Reactで取得中にログアウトした応答の分離を確認するRedで解除します。
it.skip('01-画面-08 ログアウトした利用者の遅い一覧応答は再ログイン後のタブに混ざりません', async () => {
  const 前の応答 = deferred<readonly Project[]>()
  const 前の一覧を取得する = vi.fn(() => 前の応答.promise)
  const ログインする = ログイン画面を表示する(token => ({
    ...createProjectGatewayStub(),
    getProjects: token === 'previous-token' ? 前の一覧を取得する : async () => [new Project('今の一覧')],
  }))
  ログインする('previous-token')
  await waitFor(() => 前の一覧を取得する.should.have.callCount(1))
  fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
  ログインする('next-token')
  await screen.findByRole('tab', { name: '今の一覧' })

  await act(async () => 前の応答.resolve([new Project('前の一覧')]))

  screen.getAllByRole('tab').map(tab => tab.textContent).should.deep.equal(['未指定', '今の一覧'])
})

function 一覧取得が失敗する画面を表示する(error: Error) {
  return ログイン画面を表示する(() => ({
    ...createProjectGatewayStub(),
    getProjects: vi.fn().mockRejectedValue(error),
  }))
}

function ログイン画面を表示する(createProjects: (token: string) => ProjectGateway) {
  const renderGoogleButton = vi.fn<RenderGoogleButton>(container => {
    const button = document.createElement('button')
    button.textContent = 'Googleでログイン'
    container.append(button)
  })
  render(
    <App
      health={{ checkHealth: async () => true }}
      createTimeRecords={() => createTimeRecordGatewayStub()}
      createProjects={createProjects}
      renderGoogleButton={renderGoogleButton}
    />,
  )
  return (token = 'google-id-token') => {
    const notifyCredential = renderGoogleButton.mock.lastCall?.[1]
    if (!notifyCredential) throw new Error('Googleのログイン欄が表示されていません')
    act(() => notifyCredential(token))
  }
}
