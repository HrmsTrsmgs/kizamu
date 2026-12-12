import { transformInto } from '@typesugar/mapper'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

/** SQLiteに保存する作業記録の行です。 */
export interface StoredTimeRecord {
  id: string
  startedAt: string
  endedAt: string | null
  /** 所属先のプロジェクトの識別子。所属がない場合は null。 */
  projectId: string | null
  /** 所属先のプロジェクトの名前。所属がない場合は null。 */
  projectName: string | null
}

/**
 * 作業記録をSQLiteの行に変換します。
 * @param record 保存する作業記録。
 */
export function toStoredTimeRecord(record: TimeRecord): StoredTimeRecord {
  return transformInto<TimeRecord, StoredTimeRecord>(record, {
    compute: {
      startedAt: ({ startedAt }) => startedAt.toString(),
      endedAt: ({ endedAt }) => endedAt?.toString() ?? null,
      projectId: ({ project }) => project?.id ?? null,
      projectName: ({ project }) => project?.name ?? null,
    },
  })
}

/**
 * SQLiteの行から作業記録を復元します。
 * @param record 保存された作業記録の行。
 */
export function toTimeRecord(record: StoredTimeRecord): TimeRecord {
  return new TimeRecord(
    record.id,
    Temporal.Instant.from(record.startedAt),
    record.endedAt === null ? null : Temporal.Instant.from(record.endedAt),
    record.projectId === null || record.projectName === null ? undefined : new Project(record.projectName, record.projectId),
  )
}
