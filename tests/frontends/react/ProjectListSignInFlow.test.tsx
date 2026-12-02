import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { it, vi } from 'vitest'
import App from '../../../src/frontends/react/src/App'
import type { RenderGoogleButton } from '../../../src/frontends/react/src/components/authentication/GoogleSignInButton'
import { AuthenticationRequiredError } from '../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import type { ProjectGateway } from '../../../src/frontends/react/src/presentation/projects/projectGateway'
import { createProjectGatewayStub } from './test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'

it('ログインした利用者のプロジェクト一覧がタブに表示されます', async () => {
  /** 開発プロジェクトの一覧を返す利用者の資格情報。 */
  const 認証結果 = 'account-token'
  /** 指定したトークンをログイン欄に届ける操作。 */
  const ログインする = 認証結果に対応する一覧がある画面を表示する(認証結果, [new Project('開発')])

  ログインする(認証結果)

  /** ログインに使った資格情報に対応して現れるタブ。 */
  const tab = await screen.findByRole('tab', { name: '開発' })
  tab.should.toBeInTheDocument()
})

it('プロジェクト一覧の取得に失敗すると一覧を確認できないことを案内します', async () => {
  /** 一覧取得が通信エラーになる利用者でログインする操作。 */
  const ログインする = 一覧取得が失敗する画面を表示する(new Error('通信失敗'))

  ログインする()

  /** 一覧の取得に失敗した理由を利用者に伝える通知欄。 */
  const alert = await screen.findByRole('alert')
  alert.should.toHaveTextContent('プロジェクト一覧を確認できません')
})

it('プロジェクト一覧の取得で認証を確認できないと再ログインを案内します', async () => {
  /** 一覧取得で認証を拒否される利用者としてログインする操作。 */
  const ログインする = 一覧取得が失敗する画面を表示する(new AuthenticationRequiredError())

  ログインする()

  /** 再ログインが必要になったときの案内。 */
  const alert = await screen.findByRole('alert')
  alert.should.toHaveTextContent('もう一度Googleでログインしてください')
  screen.getByRole('button', { name: 'Googleでログイン' }).should.toBeInTheDocument()
})

it('ログアウトした利用者の遅い一覧応答は再ログイン後のタブに混ざりません', async () => {
  /** 一覧応答が再ログイン後まで保留される利用者の資格情報。 */
  const 前の認証結果 = 'previous-token'
  /** 異なるセッションの応答順を操作するためのログインと待機・完了操作。 */
  const { ログインする, 前の一覧要求を待つ, 前の応答を返す } =
    一覧の応答を保留した画面を表示する(前の認証結果, [new Project('今の一覧')])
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

/**
 * 指定トークンの場合だけ指定した一覧を取得できる画面を用意します。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @param projects 対象の利用者に属するプロジェクトの一覧。
 */
function 認証結果に対応する一覧がある画面を表示する(token: string, projects: readonly Project[]) {
  return ログイン画面を表示する(/** @param 認証結果 ログイン操作から渡された ID トークン。 */ 認証結果 =>
    一覧を返すサービス(async () => 認証結果 === token ? projects : []),
  )
}

/**
 * 最初のログインへの応答を保留し、別のログインには直ちに一覧を返す画面を用意します。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @param nextProjects 後からログインした利用者の要求に返すプロジェクト一覧。
 */
function 一覧の応答を保留した画面を表示する(token: string, nextProjects: readonly Project[]) {
  /** 前の利用者に返す一覧と、その到着時点を制御する Promise。 */
  const 応答 = Promise.withResolvers<readonly Project[]>()
  /** 応答を保留した一覧の要求回数を記録するモック。 */
  const 一覧を取得する = vi.fn(() => 応答.promise)
  /** 資格情報に応じて古い接続先か新しい接続先で画面を開く操作。 */
  const ログインする = ログイン画面を表示する(/** @param 認証結果 ログイン操作から渡された ID トークン。 */ 認証結果 =>
    一覧を返すサービス(認証結果 === token ? 一覧を取得する : async () => nextProjects),
  )
  /**
   * 前の資格情報で指定回数だけ一覧が要求されるまで待ちます。
   * @param 回数 待ち合わせる一覧取得の呼び出し回数。
   */
  const 前の一覧要求を待つ = (回数: number) => waitFor(() => 一覧を取得する.should.have.callCount(回数))
  /**
   * 前のセッションに遅れて到着する一覧を React の更新内で返します。
   * @param 一覧 保留していた要求への応答として返すプロジェクト一覧。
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
 */
function 一覧取得が失敗する画面を表示する(error: Error) {
  return ログイン画面を表示する(() => 一覧を返すサービス(vi.fn().mockRejectedValue(error)))
}

/**
 * 一覧の取得だけをケース固有の応答に差し替えたサービスを作ります。
 * @param getProjects このケースでの一覧取得結果を用意する関数。
 */
function 一覧を返すサービス(getProjects: ProjectGateway['getProjects']): ProjectGateway {
  return { ...createProjectGatewayStub(), getProjects }
}

/**
 * プロジェクト取得先を差し替えた画面を描画し、ログイン欄へトークンを渡す操作を返します。
 * @param createProjects 受け取った ID トークンに対応するプロジェクトサービスを作る関数。
 */
function ログイン画面を表示する(createProjects: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => ProjectGateway) {
  /** ログイン入口を表示し、そのときの認証通知先を記録する描画モック。 */
  const renderGoogleButton = vi.fn<RenderGoogleButton>(/** @param container Google のログインボタンを取り付ける DOM 要素。 */ container => {
    /** ログイン状態の切り替わりを画面上で識別するための代替ボタン。 */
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
  return (/** 認証結果として Google から受け取る ID トークン。 */ token = 'google-id-token') => {
    /** 最後に描画した入口から受け取った認証結果の通知先。 */
    const notifyCredential = renderGoogleButton.mock.lastCall?.[1]
    if (!notifyCredential) throw new Error('Googleのログイン欄が表示されていません')
    act(() => notifyCredential(token))
  }
}
