import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { useHealthStatus } from '../../../../../../src/frontends/typescript/react/src/presentation/health/useHealthStatus'
import type { HealthGateway } from '../../../../../../src/frontends/typescript/react/src/presentation/health/healthGateway'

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
    /** 応答が保留されている間のフックの戻り値。 */
    const { result: tested } = arrangeHookWithPendingResponse()

    tested.should.have.property('current', null)
  })

  it('StrictModeで接続確認をやり直した後に破棄された確認の応答が届いても現在の表示を変更しません', async () => {
    /** 新旧の応答を任意の順番で返して表示状態を観測します。 */
    const { 古い応答, 新しい応答, tested } = arrangeStrictModeWithPendingChecks()

    await act(async () => 新しい応答.resolve(false))
    tested.should.have.property('current', false)

    await act(async () => 古い応答.resolve(true))

    tested.should.have.property('current', false)
  })

  it('StrictModeで破棄された接続確認が失敗しても現在の正常状態を変更しません', async () => {
    /** 新しい確認が正常と応答した後で、破棄済みの確認を完了させます。 */
    const { 古い応答, tested } = arrangeStrictModeWithCurrentResult(true)
    await waitFor(() => tested.should.have.property('current', true))

    await act(async () => 古い応答.reject(new Error('offline')))

    tested.should.have.property('current', true)
  })

  /**
   * 応答がまだ返らない確認を開始したフックを用意します。
   * @returns 接続確認の結果が未確定のフックの描画結果。
   */
  function arrangeHookWithPendingResponse() {
    checkHealth.mockReturnValue(new Promise<boolean>(() => {}))
    return renderHook(() => useHealthStatus(health))
  }

  /**
   * 次の確認を保留し、応答の到着時点をテスト側で制御できるようにします。
   * @returns 次の接続確認の成功・失敗を制御する保留応答。
   */
  function arrangePendingCheck() {
    /** 保留中の接続確認。 */
    const response = Promise.withResolvers<boolean>()
    checkHealth.mockReturnValueOnce(response.promise)
    return response
  }

  /**
   * StrictModeの最初と再取り付け後の確認の応答をそれぞれ保留します。
   * @returns 二回分の保留応答と、再取り付け後のフックの状態を観測する結果。
   */
  function arrangeStrictModeWithPendingChecks() {
    /** 最初の取り付けで開始した確認。 */
    const 古い応答 = arrangePendingCheck()
    /** 再取り付け後の有効な確認。 */
    const 新しい応答 = arrangePendingCheck()
    return { 古い応答, 新しい応答, tested: renderHealthStatusInStrictMode() }
  }

  /**
   * 破棄される確認だけを保留し、新しい確認は指定された結果で完了させます。
   * @param isHealthy 再取り付け後の有効な接続確認に返す結果。
   * @returns 破棄される確認の保留応答と、有効なフックの観測結果。
   */
  function arrangeStrictModeWithCurrentResult(isHealthy: boolean) {
    /** 最初の取り付けで開始した確認。 */
    const 古い応答 = arrangePendingCheck()
    checkHealth.mockResolvedValueOnce(isHealthy)
    return { 古い応答, tested: renderHealthStatusInStrictMode() }
  }

  /**
   * StrictModeで接続確認フックを取り付け、その結果を返します。
   * @returns 初期値と接続確認の応答後の更新を観測するためのフックの描画結果。
   */
  function renderHealthStatusInStrictMode() {
    return renderHook(() => useHealthStatus(health), { reactStrictMode: true }).result
  }
})
