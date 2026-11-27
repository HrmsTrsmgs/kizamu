import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import type { TimeRecordGateway } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'
import { useTimeRecorder } from '../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecorder'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = presentedRecord(記録ID, 開始時刻)
const 終了済み記録 = presentedRecord(記録ID, 開始時刻, 終了時刻)

describe('useTimeRecorder', () => {
  let service: ReturnType<typeof createTimeRecordGatewayMock>

  beforeEach(() => {
    service = createTimeRecordGatewayMock(記録, 終了済み記録)
  })

  describe('記録サービスを接続して初回一覧を取得した後', () => {
    let tested: ReturnType<typeof renderRecorder>['result']
    let rerender: ReturnType<typeof renderRecorder>['rerender']

    beforeEach(async () => {
      service.getTimeRecords.mockResolvedValueOnce([記録])
      const rendered = renderRecorder()
      tested = rendered.result
      rerender = rendered.rerender
      await waitFor(() => tested.current.state.records.should.have.lengthOf(1))
    })

    it('初期化時に一覧を一度だけ要求し、取得した一覧を状態に反映します', () => {
      service.getTimeRecords.should.have.callCount(1)
      tested.current.state.records.should.toStrictEqual([記録])
    })

    it('記録サービスが切り替わると新しいサービスから一覧を取得し、状態を更新します', async () => {
      const 次のサービス = createTimeRecordGatewayMock(記録, 終了済み記録)
      次のサービス.getTimeRecords.mockResolvedValueOnce([終了済み記録])

      rerender({ service: 次のサービス })

      await waitFor(() => tested.current.state.records.should.toStrictEqual([終了済み記録]))
      次のサービス.getTimeRecords.should.have.callCount(1)
    })

    it('記録サービスを切断すると取得済みの一覧と記録中の状態がクリアされます', () => {
      rerender({ service: undefined })

      tested.current.state.records.should.toStrictEqual([])
      tested.current.should.have.property('isRecording', false)
    })
  })

  it('記録操作で開始・終了した結果に応じて、記録中と待機中の状態を更新します', async () => {
    const { result: tested } = renderRecorder()

    await act(() => tested.current.toggleRecording())

    tested.current.should.have.property('isRecording', true)

    await act(() => tested.current.toggleRecording())

    tested.current.should.have.property('isRecording', false)
  })

  function renderRecorder() {
    return renderHook<ReturnType<typeof useTimeRecorder>, { service: TimeRecordGateway | undefined }>(
      ({ service }) => useTimeRecorder(service),
      { initialProps: { service } },
    )
  }
})
