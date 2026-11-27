import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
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

  it('StrictModeで初期化しても一覧を一度だけ要求し取得結果をフックへ反映します', async () => {
    service.getTimeRecords.mockResolvedValueOnce([記録])
    const { result: tested } = renderHook(() => useTimeRecorder(service), { reactStrictMode: true })

    await waitFor(() => tested.current.records.should.toStrictEqual([記録]))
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
})
