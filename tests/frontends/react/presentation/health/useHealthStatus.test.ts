import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { useHealthStatus } from '../../../../../src/frontends/react/src/presentation/health/useHealthStatus'
import type { HealthGateway } from '../../../../../src/frontends/react/src/presentation/health/healthGateway'

describe('useHealthStatus', () => {
  /** 応答の順番・成功・失敗を各ケースで設定できる確認処理。 */
  let checkHealth: Mock<HealthGateway['checkHealth']>
  /** 確認処理のモックをフックへ渡すための接続先。 */
  let health: HealthGateway

  beforeEach(() => {
    checkHealth = vi.fn<HealthGateway['checkHealth']>()
    health = { checkHealth }
  })

  it('サーバーの応答を待つ間、接続状態は未確定を表すnullです', () => {
    checkHealth.mockReturnValue(new Promise<boolean>(() => {}))

    /** 応答が保留されている間のフックの戻り値。 */
    const { result: tested } = renderHook(() => useHealthStatus(health))

    tested.should.have.property('current', null)
  })

  it('StrictModeで接続確認をやり直した後に破棄された確認の応答が届いても現在の表示を変更しません', async () => {
    /** 先の取り付けで開始され、後から完了する確認。 */
    const 古い応答 = Promise.withResolvers<boolean>()
    /** 取り付け直した後に開始された有効な確認。 */
    const 新しい応答 = Promise.withResolvers<boolean>()
    checkHealth.mockReturnValueOnce(古い応答.promise).mockReturnValueOnce(新しい応答.promise)
    /** 新旧の応答を返すたびに表示状態を確認する購読結果。 */
    const { result: tested } = renderHook(() => useHealthStatus(health), { reactStrictMode: true })

    await act(async () => 新しい応答.resolve(false))
    tested.should.have.property('current', false)

    await act(async () => 古い応答.resolve(true))

    tested.should.have.property('current', false)
  })

  it('StrictModeで破棄された接続確認が失敗しても現在の正常状態を変更しません', async () => {
    /** 新しい成功応答の後に失敗させる、破棄済みの確認。 */
    const 古い応答 = Promise.withResolvers<boolean>()
    checkHealth.mockReturnValueOnce(古い応答.promise).mockResolvedValueOnce(true)
    /** 古い失敗で上書きされないことを検証するフックの戻り値。 */
    const { result: tested } = renderHook(() => useHealthStatus(health), { reactStrictMode: true })
    await waitFor(() => tested.should.have.property('current', true))

    await act(async () => 古い応答.reject(new Error('offline')))

    tested.should.have.property('current', true)
  })
})
