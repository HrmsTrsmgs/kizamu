import { useEffect, useState, useSyncExternalStore } from 'react'
import type { TimeRecordGateway } from './timeRecordGateway'
import { TimeRecorderViewModel } from './timeRecorderViewModel'

/**
 * 画面に最新の記録一覧・進行状態・操作可否と、記録の開始・終了を切り替える操作を提供します。
 * @param timeRecords この画面の存続中に使用する、記録の一覧取得・開始・終了のゲートウェイ。
 * @returns 現在の表示状態、所属ごとの記録取得と記録開始・終了の切り替え操作。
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
    /**
     * 選択した所属の記録を取得します。
     * @param project 表示する対象のプロジェクト。undefined または識別子未設定のプロジェクトの場合は、所属識別子のない記録を対象にします。
     * @returns 指定した所属に対応する、表示順の作業記録一覧。
     */
    recordsFor: (project: Parameters<typeof viewModel.recordsFor>[0]) => viewModel.recordsFor(project),
    /**
     * 指定した所属の進行中の記録を取得します。
     * @param project 進行中の記録を探す所属先。undefined または識別子未設定のプロジェクトの場合は、所属識別子のない記録を対象にします。
     * @returns 指定した所属の最初の進行中の記録。存在しなければ null。
     */
    activeRecordFor: (project: Parameters<typeof viewModel.activeRecordFor>[0]) => viewModel.activeRecordFor(project),
    /**
     * 指定した進行中の記録の終了を要求します。
     * @param record 終了する作業記録。
     * @returns 終了要求とモデルの状態更新が完了する Promise。操作できない状態では要求せずに完了します。
     */
    endRecording: (record: Parameters<typeof viewModel.endRecording>[0]) => viewModel.endRecording(record),
    /**
     * 指定したプロジェクトの記録開始を要求します。
     * @param project 記録を開始する所属先。
     * @returns 開始要求とモデルの状態更新が完了する Promise。操作できない状態では要求せずに完了します。
     */
    startRecordingFor: (project: Parameters<typeof viewModel.startRecordingFor>[0]) => viewModel.startRecordingFor(project),
    /**
     * 記録中なら終了を、待機中なら開始を要求します。
     * @returns 操作とモデルの状態更新が完了する Promise。操作できない状態では要求せずに完了します。
     */
    toggleRecording: viewModel.toggleRecording
  }
}
