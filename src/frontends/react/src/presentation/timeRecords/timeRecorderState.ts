import type { Project, TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordPresentation } from './timeRecordPresentation'

export type TimeRecorderState = Readonly<{
  selectedProject?: Project
  projectEndTargets: ReadonlyMap<Project | undefined, TimeRecord>
  records: readonly TimeRecordPresentation[]
  displayedRecord: TimeRecordPresentation | null
}>

export type TimeRecorderAction =
  | { type: 'sessionEnded' }
  | { type: 'projectSelected', project: Project | undefined }
  | { type: 'recordsLoaded', records: readonly TimeRecordPresentation[], updatedRecords?: readonly TimeRecordPresentation[] }
  | { type: 'recordStarted', record: TimeRecordPresentation, project: Project | undefined }
  | { type: 'recordEnded', record: TimeRecordPresentation, project: Project | undefined }

export const initialTimeRecorderState: TimeRecorderState = {
  records: [],
  projectEndTargets: new Map(),
  displayedRecord: null,
}

// 操作欄の表示対象と、選択中のプロジェクトで終了する記録は別々に扱います。
export function getTimeRecorderViewState({ projectEndTargets, ...state }: TimeRecorderState) {
  return { ...state, endTarget: projectEndTargets.get(state.selectedProject) ?? null }
}

export function timeRecorderReducer(
  state: TimeRecorderState,
  action: TimeRecorderAction,
): TimeRecorderState {
  switch (action.type) {
    case 'sessionEnded':
      return { ...initialTimeRecorderState, selectedProject: state.selectedProject }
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
  state: TimeRecorderState,
  loadedRecords: readonly TimeRecordPresentation[],
  updates: readonly TimeRecordPresentation[],
): TimeRecorderState {
  const records = mergeLoadedRecords(loadedRecords, updates)
  return {
    ...state,
    records,
    displayedRecord: records.find(({ record }) => record.id === state.displayedRecord?.record.id) ?? state.displayedRecord,
    projectEndTargets: getEndTargetsAfterLoad(state, records, updates),
  }
}

function findOpenRecord(records: readonly TimeRecordPresentation[], id: string) {
  return records.find(({ record }) => record.id === id && record.endedAt === null)?.record
}

function mergeLoadedRecords(
  loadedRecords: readonly TimeRecordPresentation[],
  updates: readonly TimeRecordPresentation[],
): TimeRecordPresentation[] {
  const latestUpdates = new Map<string, TimeRecordPresentation>()
  for (const update of updates) {
    const id = update.record.id
    // Records absent from the snapshot follow the order of their first update.
    latestUpdates.set(id, update)
  }

  const records = loadedRecords.map(loaded => latestUpdates.get(loaded.record.id) ?? loaded)
  for (const { record } of loadedRecords) latestUpdates.delete(record.id)
  return [...records, ...latestUpdates.values()]
}

function getEndTargetsAfterLoad(
  state: TimeRecorderState,
  records: readonly TimeRecordPresentation[],
  updates: readonly TimeRecordPresentation[],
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
  const available = records.find(({ record }) => record.endedAt === null && !assignedIds.has(record.id))
  if (available) targets.set(state.selectedProject, available.record)
  return targets
}
