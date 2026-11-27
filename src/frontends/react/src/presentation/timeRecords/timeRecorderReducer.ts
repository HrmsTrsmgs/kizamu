import type { Project } from 'kizamu-domain-typescript'
import type { TimeRecordViewData } from './timeRecordViewData'
import {
  timeRecordListReducer,
  type TimeRecordChangedViewAction,
  type TimeRecordsLoadedViewAction,
} from './timeRecordListReducer'
import {
  assignEndTarget,
  findEndTarget,
  reconcileEndTargets,
  unassignEndTarget,
  type TimeRecordEndTargetViewState,
} from './timeRecordEndTargetTracker'

export type TimeRecorderViewState = Readonly<{
  selectedProject?: Project
  projectEndTargets: TimeRecordEndTargetViewState
  records: readonly TimeRecordViewData[]
  displayedRecord: TimeRecordViewData | null
}>

export type TimeRecorderViewAction =
  | { type: 'sessionEnded' }
  | { type: 'projectSelected', project: Project | undefined }
  | TimeRecordsLoadedViewAction
  | (TimeRecordChangedViewAction & { project: Project | undefined })

export const initialTimeRecorderViewState: TimeRecorderViewState = {
  records: [],
  projectEndTargets: new Map(),
  displayedRecord: null,
}

// 操作欄の表示対象と、選択中のプロジェクトで終了する記録は別々に扱います。
export function getTimeRecorderViewState({ projectEndTargets, ...state }: TimeRecorderViewState) {
  return { ...state, endTarget: findEndTarget(projectEndTargets, state.selectedProject) }
}

/** 記録画面の操作結果を一覧、終了対象、操作欄に反映します。 */
export function timeRecorderReducer(
  state: TimeRecorderViewState,
  action: TimeRecorderViewAction,
): TimeRecorderViewState {
  switch (action.type) {
    case 'sessionEnded':
      return { ...initialTimeRecorderViewState, selectedProject: state.selectedProject }
    case 'projectSelected':
      return { ...state, selectedProject: action.project }
    case 'recordsLoaded':
      return applyLoadedRecords(state, action)
    case 'recordStarted':
      return {
        ...state,
        projectEndTargets: assignEndTarget(state.projectEndTargets, action.project, action.record.record),
        records: timeRecordListReducer(state.records, action),
        displayedRecord: action.project === state.selectedProject ? action.record : state.displayedRecord,
      }
    case 'recordEnded':
      return {
        ...state,
        projectEndTargets: unassignEndTarget(state.projectEndTargets, action.project),
        records: timeRecordListReducer(state.records, action),
        displayedRecord: state.displayedRecord === null ? null : action.record,
      }
  }
}

function applyLoadedRecords(state: TimeRecorderViewState, action: TimeRecordsLoadedViewAction): TimeRecorderViewState {
  const updates = action.updatedRecords ?? []
  const records = timeRecordListReducer(state.records, { ...action, updatedRecords: updates })
  return {
    ...state,
    records,
    displayedRecord: records.find(({ record }) => record.id === state.displayedRecord?.record.id) ?? state.displayedRecord,
    projectEndTargets: reconcileEndTargets(state.projectEndTargets, state.selectedProject, records, updates),
  }
}
