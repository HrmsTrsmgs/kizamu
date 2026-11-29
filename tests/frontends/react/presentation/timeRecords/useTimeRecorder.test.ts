import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'
import { deferred } from '../../test/deferred'
import { useTimeRecorder } from '../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecorder'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
const 終了済み記録 = 記録.end(Temporal.Instant.from('2026-08-01T10:30:00Z'))

describe('useTimeRecorder', () => {
  let service: ReturnType<typeof createTimeRecordGatewayMock>

  beforeEach(() => {
    service = createTimeRecordGatewayMock(記録, 終了済み記録)
  })

  it('StrictModeで初期化して再描画しても一覧を一度だけ要求し取得結果をフックへ反映します', async () => {
    service.getTimeRecords.mockResolvedValueOnce([記録])
    const { result: tested, rerender } = renderHook(() => useTimeRecorder(service), { reactStrictMode: true })

    await waitFor(() => tested.current.records.should.toStrictEqual([記録]))
    rerender()

    service.getTimeRecords.should.have.callCount(1)
  })

  it('記録の開始・終了した結果に応じて画面へ通知する記録状態を更新します', async () => {
    const { result: tested } = renderHook(() => useTimeRecorder(service))
    await waitFor(() => tested.current.canOperate.should.equal(true))

    await act(() => tested.current.toggleRecording())
    tested.current.should.have.property('activeRecord', 記録)

    await act(() => tested.current.toggleRecording())
    tested.current.should.have.property('activeRecord', null)
  })

  it('取り外したフックの初回一覧が届いても新しいフックの記録は変わりません', async () => {
    const 応答 = deferred<readonly TimeRecord[]>()
    service.getTimeRecords.mockReturnValueOnce(応答.promise)
    const 前のフック = renderHook(() => useTimeRecorder(service))
    service.getTimeRecords.should.have.callCount(1)
    前のフック.unmount()
    const tested = await 記録一覧が空の新しいフックを用意する()

    await act(async () => 応答.resolve([記録]))

    tested.current.records.should.deep.equal([])
    tested.current.canOperate.should.equal(true)
  })

  it('取り外したフックの開始結果が届いても新しいフックの記録は変わりません', async () => {
    const 応答 = deferred<TimeRecord>()
    service.startTimeRecord.mockReturnValueOnce(応答.promise)
    const 前のフック = renderHook(() => useTimeRecorder(service))
    await waitFor(() => 前のフック.result.current.canOperate.should.equal(true))
    act(() => { void 前のフック.result.current.toggleRecording() })
    service.startTimeRecord.should.have.callCount(1)
    前のフック.unmount()
    const tested = await 記録一覧が空の新しいフックを用意する()

    await act(async () => 応答.resolve(記録))

    tested.current.records.should.deep.equal([])
    tested.current.canOperate.should.equal(true)
  })

  it('前の記録があっても新しいフックはそのサービスの空の一覧を使います', async () => {
    service.getTimeRecords.mockResolvedValueOnce([記録])
    const 前のフック = renderHook(() => useTimeRecorder(service))
    await waitFor(() => 前のフック.result.current.records.should.toStrictEqual([記録]))
    前のフック.unmount()

    const tested = await 記録一覧が空の新しいフックを用意する()

    tested.current.records.should.deep.equal([])
    tested.current.should.have.property('activeRecord', null)
  })
})

async function 記録一覧が空の新しいフックを用意する() {
  const gateway = createTimeRecordGatewayStub()
  const { result } = renderHook(() => useTimeRecorder(gateway))
  await waitFor(() => result.current.canOperate.should.equal(true))
  return result
}
