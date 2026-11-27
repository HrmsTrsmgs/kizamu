import type { Project, TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordViewData } from './timeRecordViewData'

export type TimeRecorderViewState = Readonly<{
  selectedProject?: Project
  projectEndTargets: ReadonlyMap<Project | undefined, TimeRecord>
  records: readonly TimeRecordViewData[]
  displayedRecord: TimeRecordViewData | null
}>

export type TimeRecorderViewAction =
  | { type: 'sessionEnded' }
  | { type: 'projectSelected', project: Project | undefined }
  | { type: 'recordsLoaded', records: readonly TimeRecordViewData[], updatedRecords?: readonly TimeRecordViewData[] }
  | { type: 'recordStarted', record: TimeRecordViewData, project: Project | undefined }
  | { type: 'recordEnded', record: TimeRecordViewData, project: Project | undefined }

export const initialTimeRecorderViewState: TimeRecorderViewState = {
  records: [],
  projectEndTargets: new Map(),
  displayedRecord: null,
}

// 操作欄の表示対象と、選択中のプロジェクトで終了する記録は別々に扱います。
export function getTimeRecorderViewState({ projectEndTargets, ...state }: TimeRecorderViewState) {
  return { ...state, endTarget: projectEndTargets.get(state.selectedProject) ?? null }
}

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
      return applyLoadedRecords(state, action.records, action.updatedRecords ?? [])
    case 'recordStarted':
      return {
        ...state,
        projectEndTargets: new Map(state.projectEndTargets).set(action.project, action.record.record),
        records: [...state.records, action.record],
        displayedRecord: action.project === state.selectedProject ? action.record : state.displayedRecord,
      }
    case 'recordEnded': {
      const projectEndTargets = new Map(state.projectEndTargets)
      projectEndTargets.delete(action.project)
      return {
        ...state,
        projectEndTargets,
        records: state.records.map(record => record.record.id === action.record.record.id ? action.record : record),
        displayedRecord: state.displayedRecord === null ? null : action.record,
      }
    }
  }
}

function applyLoadedRecords(
  state: TimeRecorderViewState,
  loadedRecords: readonly TimeRecordViewData[],
  updates: readonly TimeRecordViewData[],
): TimeRecorderViewState {
  const records = mergeLoadedRecords(loadedRecords, updates)
  return {
    ...state,
    records,
    displayedRecord: records.find(({ record }) => record.id === state.displayedRecord?.record.id) ?? state.displayedRecord,
    projectEndTargets: getEndTargetsAfterLoad(state, records, updates),
  }
}

function findOpenRecord(records: readonly TimeRecordViewData[], id: string) {
  return records.find(({ record }) => record.id === id && record.isRecording)?.record
}

function mergeLoadedRecords(
  loadedRecords: readonly TimeRecordViewData[],
  updates: readonly TimeRecordViewData[],
): TimeRecordViewData[] {
  const latestUpdates = new Map<string, TimeRecordViewData>()
  for (const update of updates) {
    // Records absent from the snapshot follow the order of their first update.
    latestUpdates.set(update.record.id, update)
  }

  const records = loadedRecords.map(loaded => latestUpdates.get(loaded.record.id) ?? loaded)
  for (const { record } of loadedRecords) latestUpdates.delete(record.id)
  return [...records, ...latestUpdates.values()]
}

function getEndTargetsAfterLoad(
  state: TimeRecorderViewState,
  records: readonly TimeRecordViewData[],
  updates: readonly TimeRecordViewData[],
) {
  const targets = new Map<Project | undefined, TimeRecord>()
  for (const [project, previous] of state.projectEndTargets) {
    if (project === state.selectedProject) continue
    const open = findOpenRecord(records, previous.id)
    if (open) targets.set(project, open)
  }

  const previous = state.projectEndTargets.get(state.selectedProject)
  const updatedTarget = previous && findOpenRecord(updates, previous.id)
  if (updatedTarget) return targets.set(state.selectedProject, updatedTarget)

  const assignedIds = new Set(Array.from(targets.values(), record => record.id))
  const available = records.find(({ record }) => record.isRecording && !assignedIds.has(record.id))
  if (available) targets.set(state.selectedProject, available.record)
  return targets
}
