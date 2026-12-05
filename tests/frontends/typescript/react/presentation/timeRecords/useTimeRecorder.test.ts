import { act, renderHook, waitFor } from '@testing-library/react'
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'
import { useTimeRecorder } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/useTimeRecorder'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

/** 開始応答と初回一覧で利用する進行中の記録。 */
const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
/** 同じ識別子を保ったまま終了した、ゲートウェイの既定応答。 */
const 終了済み記録 = 記録.end(Temporal.Instant.from('2026-08-01T10:30:00Z'))

describe('useTimeRecorder', () => {
  /** 各ケースで独立した、記録APIの呼び出し回数と結果を観測するモック。 */
  let service: ReturnType<typeof createTimeRecordGatewayMock>

  beforeEach(() => {
    service = createTimeRecordGatewayMock(記録, 終了済み記録)
  })

  it('StrictModeで初期化して再描画しても一覧を一度だけ要求し取得結果をフックへ反映します', async () => {
    /** StrictModeで同じフックを再描画し、初回取得の回数と反映した一覧を観測します。 */
    const { result: tested, rerender } = arrangeRecorderWithList([記録], true)

    await waitFor(() => tested.current.records.should.toStrictEqual([記録]))
    rerender()

    service.getTimeRecords.should.have.callCount(1)
  })

  it('記録操作の要求がサービスに届き操作中と確定後のスナップショットを購読で受け取ります', async () => {
    /** 開始要求の応答を保留し、フックの途中状態を観測できるようにします。 */
    const { 応答, result: tested } = await arrangeRecorderWithPendingStart()

    act(() => { void tested.current.toggleRecording() })
    service.startTimeRecord.should.have.callCount(1)
    tested.current.canOperate.should.equal(false)

    await act(async () => 応答.resolve(記録))

    tested.current.records.should.toStrictEqual([記録])
    tested.current.should.have.property('activeRecord', 記録)
    tested.current.canOperate.should.equal(true)
  })

  it('初回一覧取得に失敗したスナップショットを購読で受け取ります', async () => {
    /** 一覧の初回取得に失敗した時点の通知を受け取るフックの結果。 */
    const { result: tested } = arrangeRecorderWithListFailure(new Error('一覧取得失敗'))

    await waitFor(() => tested.current.isStateUnconfirmed.should.equal(true))
    tested.current.canOperate.should.equal(false)
  })

  it('取り外したフックの初回一覧が届いても新しいフックの記録は変わりません', async () => {
    /** 初回の一覧を保留し、その応答前に取り外すフック。 */
    const { 応答, ...前のフック } = arrangeRecorderWithPendingList()
    service.getTimeRecords.should.have.callCount(1)
    前のフック.unmount()
    /** 前の一覧応答が届いても、空の一覧を保持するか照合する新しいフック。 */
    const tested = await arrangeNewRecorderWithEmptyList()

    await act(async () => 応答.resolve([記録]))

    tested.current.records.should.deep.equal([])
    tested.current.canOperate.should.equal(true)
  })

  it('取り外したフックの開始結果が届いても新しいフックの記録は変わりません', async () => {
    /** 開始要求を送ってから、応答に先立って取り外すフック。 */
    const { 応答, ...前のフック } = await arrangeRecorderWithPendingStart()
    act(() => { void 前のフック.result.current.toggleRecording() })
    service.startTimeRecord.should.have.callCount(1)
    前のフック.unmount()
    /** 前の開始結果が混入しないことを確認する、別のサービスで開いたフック。 */
    const tested = await arrangeNewRecorderWithEmptyList()

    await act(async () => 応答.resolve(記録))

    tested.current.records.should.deep.equal([])
    tested.current.canOperate.should.equal(true)
  })

  it('前の記録があっても新しいフックはそのサービスの空の一覧を使います', async () => {
    /** 過去の一覧を読み込ませ、別のフックへの引き継ぎがないことを確認する比較元。 */
    const 前のフック = arrangeRecorderWithList([記録])
    await waitFor(() => 前のフック.result.current.records.should.toStrictEqual([記録]))
    前のフック.unmount()

    /** 新しいサービスの初回一覧を読み終えた後の状態。 */
    const tested = await arrangeNewRecorderWithEmptyList()

    tested.current.records.should.deep.equal([])
    tested.current.should.have.property('activeRecord', null)
  })

  /** 指定した初回一覧で記録フックを描画します。 */
  function arrangeRecorderWithList(records: readonly TimeRecord[], reactStrictMode = false) {
    service.getTimeRecords.mockResolvedValueOnce(records)
    return arrangeRecorder(reactStrictMode)
  }

  /** 初回一覧の取得が指定の例外で失敗する記録フックを描画します。 */
  function arrangeRecorderWithListFailure(error: Error) {
    service.getTimeRecords.mockRejectedValueOnce(error)
    return arrangeRecorder()
  }

  /** 初回一覧の応答を保留する記録フックを描画します。 */
  function arrangeRecorderWithPendingList() {
    /** テスト側から完了を制御する初回一覧。 */
    const 応答 = Promise.withResolvers<readonly TimeRecord[]>()
    service.getTimeRecords.mockReturnValueOnce(応答.promise)
    return { 応答, ...arrangeRecorder() }
  }

  /** 開始要求を保留できるフックを用意し、初回取得の完了まで待ちます。 */
  async function arrangeRecorderWithPendingStart() {
    /** テスト側から完了を制御する開始応答。 */
    const 応答 = Promise.withResolvers<TimeRecord>()
    service.startTimeRecord.mockReturnValueOnce(応答.promise)
    /** 初回一覧取得後に記録開始を試すフック。 */
    const hook = arrangeRecorder()
    await waitFor(() => hook.result.current.canOperate.should.equal(true))
    return { 応答, ...hook }
  }

  /** 各テスト専用の記録サービスを使って記録フックを描画します。 */
  function arrangeRecorder(reactStrictMode = false) {
    return renderHook(() => useTimeRecorder(service), { reactStrictMode })
  }
})

/** 新しいゲートウェイでフックを表示し、空の初回一覧が確定して操作可能になるまで待ちます。 */
async function arrangeNewRecorderWithEmptyList() {
  /** 前のフックとは状態を共有しない、空の一覧を返すゲートウェイ。 */
  const gateway = createTimeRecordGatewayStub()
  /** 初回取得の完了を待ってから呼び出し側へ渡す公開状態。 */
  const { result } = renderHook(() => useTimeRecorder(gateway))
  await waitFor(() => result.current.canOperate.should.equal(true))
  return result
}
