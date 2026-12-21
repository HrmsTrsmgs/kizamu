// @vitest-environment node
import { setImmediate } from 'node:timers/promises'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../../../../should.mjs'
import type { ProjectGateway } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectGateway'
import { ProjectRenameViewModel } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectRenameViewModel'
import { createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'

describe('ProjectRenameViewModel', () => {
  /** 最初に名前変更の対象として選ぶプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  /** 開発から名前変更の対象を切り替える先のプロジェクト。 */
  const 調査 = new Project('調査', 'research')
  /** 名前変更要求の入力と回数を観測し、応答を制御する通信の代役。 */
  let renameProject: Mock<ProjectGateway['renameProject']>
  /** 対象、入力状態、保存操作の検証対象。 */
  let tested: ProjectRenameViewModel

  beforeEach(() => {
    renameProject = vi.fn<ProjectGateway['renameProject']>().mockResolvedValue(undefined)
    tested = new ProjectRenameViewModel(createProjectGatewayStubWith({ renameProject }))
  })

  // 06-状態-03 Reactの名前変更対象の初期状態が未検証です。対象未選択の公開契約を直接確認する工程で解除します。
  it.skip('作成直後は名前変更の対象が未選択です', () => {
    should.equal(tested.targetProject, null)
  })

  // 06-状態-04 Reactの名前変更対象と下書きの切替が未検証です。切替時に対象と現在名を更新し未保存の入力を破棄する契約を確認する工程で解除します。
  it.skip('名前変更の対象を切り替えると選択対象と入力欄が切り替わり未保存の入力は戻りません', () => {
    tested.open(開発)
    tested.changeName('製品開発')
    tested.projectName.should.equal('製品開発')

    tested.open(調査)

    tested.projectName.should.equal('調査')
    should.equal(tested.targetProject, 調査)

    tested.open(開発)

    tested.projectName.should.equal('開発')
    should.equal(tested.targetProject, 開発)
  })

  // 06-状態-05 Reactの名前変更対象を切り替えた後の保存要求が未検証です。切り替え先と新しい入力による要求が一度だけ行われることを確認する工程で解除します。
  it.skip('名前変更の対象を切り替えて保存すると切り替え先と新しく入力した名前で一度だけ変更を要求します', async () => {
    tested.open(開発)
    tested.changeName('製品開発')
    tested.open(調査)
    tested.changeName('市場調査')

    await tested.rename()

    renameProject.mock.calls.should.toStrictEqual([[調査, '市場調査']])
  })

  // 06-状態-06 Reactの名前変更操作が通信先の応答完了を待つことが未検証です。要求の完了を待つ公開契約を直接確認する工程で解除します。
  it.skip('名前変更の操作はサービスの要求完了を待ちます', async () => {
    /** 名前変更要求の到着を観測し、その応答を完了させる操作。 */
    const { request: 要求, response: 応答 } = arrangePendingRename()

    /** 名前変更操作の完了を表す Promise。 */
    const 保存 = tested.rename()

    try {
      await Promise.race([要求.promise, 保存])
      renameProject.mock.calls.should.toStrictEqual([[開発, '製品開発']])

      ;(await Promise.race([保存.then(() => true), setImmediate(false)])).should.equal(false)
    } finally {
      応答.resolve()
    }

    await 保存
  }, 5000)

  /**
   * 開発を選んで新しい名前を入力し、変更要求の開始と応答完了をテストから観測・制御できる状態を用意します。
   * @returns 名前変更要求の到着を通知する完了源と、保留した応答を完了させる操作。
   */
  function arrangePendingRename() {
    /** 通信先に名前変更要求が届いたことを通知する完了源。 */
    const request = Promise.withResolvers<void>()
    /** 保留中の名前変更要求の応答。 */
    const response = Promise.withResolvers<void>()
    renameProject.mockImplementation(() => {
      request.resolve()
      return response.promise
    })
    tested.open(開発)
    tested.changeName('製品開発')
    return { request, response }
  }
})
