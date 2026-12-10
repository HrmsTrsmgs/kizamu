import { act, renderHook } from '@testing-library/react'
import { beforeEach, describe, it, vi } from 'vitest'
import { useRecordingSession } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/useRecordingSession'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('useRecordingSession', () => {
  /** フックの操作と、接続先の生成順・生成したサービスの観測先。 */
  let fixture: ReturnType<typeof arrangeRecordingSession>

  beforeEach(() => {
    fixture = arrangeRecordingSession()
  })

  it('認証結果を受け取るたびに記録、プロジェクトの順で同じトークンに対応する接続先を作ります', () => {
    const { tested, 生成順序, createTimeRecords, createProjects } = fixture

    act(() => tested.current.signIn('first-id-token'))
    act(() => tested.current.signIn('next-id-token'))

    生成順序.should.deep.equal(['記録:first-id-token', 'プロジェクト:first-id-token', '記録:next-id-token', 'プロジェクト:next-id-token'])
    tested.current.should.have.property('session').that.deep.equal({
      timeRecords: createTimeRecords.mock.results[1].value,
      projectGateway: createProjects.mock.results[1].value
    })
  })

  /**
   * 各接続先の生成順と生成結果を観測できるセッションフックを用意します。
   * @returns フックの公開操作、サービスの生成順と各生成結果を観測する代役。
   */
  function arrangeRecordingSession() {
    /** 接続先の生成順と、それぞれに渡されたトークンの記録。 */
    const 生成順序: string[] = []
    /** 記録サービスの生成を観測する接続先。 */
    const createTimeRecords = vi.fn((
      /** 記録サービスの生成元へ渡されたIDトークン。 */
      token: string
    ) => {
      生成順序.push(`記録:${token}`)
      return createTimeRecordGatewayStub()
    })
    /** プロジェクトサービスの生成を観測する接続先。 */
    const createProjects = vi.fn((
      /** プロジェクトサービスの生成元へ渡されたIDトークン。 */
      token: string
    ) => {
      生成順序.push(`プロジェクト:${token}`)
      return createProjectGatewayStub()
    })
    /** ログイン結果を接続先の生成へ渡すフック。 */
    const { result: tested } = renderHook(() => useRecordingSession(createTimeRecords, createProjects))
    return { tested, 生成順序, createTimeRecords, createProjects }
  }
})
