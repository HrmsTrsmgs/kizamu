import { useEffect, useState, useSyncExternalStore } from 'react'
import type { TimeRecordGateway } from './timeRecordGateway'
import { TimeRecorderViewModel } from './timeRecorderViewModel'

/**
 * 記録一覧・進行状態・操作可否を購読し、画面から開始と終了を切り替える操作を提供します。
 * @param timeRecords 記録の一覧取得・開始・終了を受け持つゲートウェイ。
 */
export function useTimeRecorder(timeRecords: TimeRecordGateway) {
  /** このマウントの間、初回取得と操作状態を保持するモデル。 */
  const [viewModel] = useState(() => new TimeRecorderViewModel(timeRecords))
  /** モデルが最後に購読者へ通知した、記録一覧と操作可否の状態。 */
  const snapshot = useSyncExternalStore(viewModel.subscribe, viewModel.getSnapshot)

  useEffect(() => {
    void viewModel.loadTimeRecords()
  }, [viewModel])

  return {
    ...snapshot,
    /** 全記録を基に指定した記録の実質時間を返す。 */
    apportionedDurationFor: (record: Parameters<typeof viewModel.apportionedDurationFor>[0]) => viewModel.apportionedDurationFor(record),
    /**
     * 全記録を基に指定した記録の按分時間帯を時系列で返し、記録中なら null を返します。
     * @param record 対象記録。終了済みの場合は一覧に同じ ID の終了済み記録が必要です。
     * @returns 指定記録の按分時間帯。記録中なら null。
     * @throws {TypeError} 終了済みの指定記録と同じ ID の終了済み記録が一覧にない場合。
     */
    apportionedPeriodsFor: (record: Parameters<typeof viewModel.apportionedPeriodsFor>[0]) => viewModel.apportionedPeriodsFor(record),
    /** 選択した所属の記録を取得する。 */
    recordsFor: (project: Parameters<typeof viewModel.recordsFor>[0]) => viewModel.recordsFor(project),
    /** 指定した所属に進行中の記録がある場合に返す。 */
    activeRecordFor: (project: Parameters<typeof viewModel.activeRecordFor>[0]) => viewModel.activeRecordFor(project),
    /** 記録中なら終了を、待機中なら開始を要求する。 */
    toggleRecording: viewModel.toggleRecording
  }
}
