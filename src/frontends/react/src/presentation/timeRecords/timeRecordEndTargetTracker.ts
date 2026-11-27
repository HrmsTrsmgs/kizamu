import type { Project, TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordViewData } from './timeRecordViewData'

/** プロジェクトごとの終了対象。未指定のプロジェクトも同じ割り当てとして扱います。 */
export type TimeRecordEndTargetViewState = ReadonlyMap<Project | undefined, TimeRecord>

export function findEndTarget(targets: TimeRecordEndTargetViewState, project: Project | undefined) {
  return targets.get(project) ?? null
}

export function assignEndTarget(
  targets: TimeRecordEndTargetViewState,
  project: Project | undefined,
  record: TimeRecord,
): TimeRecordEndTargetViewState {
  return new Map(targets).set(project, record)
}

export function unassignEndTarget(
  targets: TimeRecordEndTargetViewState,
  project: Project | undefined,
): TimeRecordEndTargetViewState {
  const remaining = new Map(targets)
  remaining.delete(project)
  return remaining
}

/** 合成済みの一覧に合わせて終了対象を更新し、取得中に操作した選択中の終了対象を優先します。 */
export function reconcileEndTargets(
  previousTargets: TimeRecordEndTargetViewState,
  selectedProject: Project | undefined,
  records: readonly TimeRecordViewData[],
  updates: readonly TimeRecordViewData[],
): TimeRecordEndTargetViewState {
  const targets = new Map<Project | undefined, TimeRecord>()
  for (const [project, previous] of previousTargets) {
    if (project === selectedProject) continue
    const open = findOpenRecord(records, previous.id)
    if (open) targets.set(project, open)
  }

  const previous = previousTargets.get(selectedProject)
  const updatedTarget = previous && findOpenRecord(updates, previous.id)
  if (updatedTarget) return targets.set(selectedProject, updatedTarget)

  const assignedIds = new Set(Array.from(targets.values(), record => record.id))
  const available = records.find(({ record }) => record.isRecording && !assignedIds.has(record.id))
  if (available) targets.set(selectedProject, available.record)
  return targets
}

function findOpenRecord(records: readonly TimeRecordViewData[], id: string) {
  return records.find(({ record }) => record.id === id && record.isRecording)?.record
}
