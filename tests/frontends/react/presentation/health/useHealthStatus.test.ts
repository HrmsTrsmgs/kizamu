import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { useHealthStatus } from '../../../../../src/frontends/react/src/presentation/health/useHealthStatus'
import type { HealthGateway } from '../../../../../src/frontends/react/src/presentation/health/healthGateway'
import { deferred } from '../../test/deferred'

describe('useHealthStatus', () => {
  let checkHealth: Mock<HealthGateway['checkHealth']>
  let health: HealthGateway

  beforeEach(() => {
    checkHealth = vi.fn<HealthGateway['checkHealth']>()
    health = { checkHealth }
  })

  it('サーバーの応答を待つ間、接続状態は未確定を表すnullです', () => {
    checkHealth.mockReturnValue(new Promise<boolean>(() => {}))

    const { result: tested } = renderHook(() => useHealthStatus(health))

    tested.should.have.property('current', null)
  })

  it.each([true, false])('サーバーの接続確認が完了すると、その結果（%s）を接続状態として返します', async isHealthy => {
    checkHealth.mockResolvedValue(isHealthy)

    const { result: tested } = renderHook(() => useHealthStatus(health))

    await waitFor(() => tested.should.have.property('current', isHealthy))
  })

  it('接続確認で通信エラーが起きると、接続状態は失敗を表すfalseです', async () => {
    checkHealth.mockImplementation(async () => { throw new Error('offline') })

    const { result: tested } = renderHook(() => useHealthStatus(health))

    await waitFor(() => tested.should.have.property('current', false))
  })

  it('StrictModeで接続確認をやり直した後に破棄された確認の応答が届いても現在の表示を変更しません', async () => {
    const 古い応答 = deferred<boolean>()
    const 新しい応答 = deferred<boolean>()
    checkHealth.mockReturnValueOnce(古い応答.promise).mockReturnValueOnce(新しい応答.promise)
    const { result: tested } = renderHook(() => useHealthStatus(health), { reactStrictMode: true })

    await act(async () => 新しい応答.resolve(false))
    tested.should.have.property('current', false)

    await act(async () => 古い応答.resolve(true))

    tested.should.have.property('current', false)
  })

  it('StrictModeで破棄された接続確認が失敗しても現在の正常状態を変更しません', async () => {
    const 古い応答 = deferred<boolean>()
    checkHealth.mockReturnValueOnce(古い応答.promise).mockResolvedValueOnce(true)
    const { result: tested } = renderHook(() => useHealthStatus(health), { reactStrictMode: true })
    await waitFor(() => tested.should.have.property('current', true))

    await act(async () => 古い応答.reject(new Error('offline')))

    tested.should.have.property('current', true)
  })
})
