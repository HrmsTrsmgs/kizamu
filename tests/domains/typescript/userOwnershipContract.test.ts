import { expect, it } from 'vitest'
import { should } from '../../should.mjs'
import { Project, User, TimeRecord, ProjectNotOwnedError, RecordNotOwnedError } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

/** 記録の開始時刻。 */
const startedAt = Temporal.Instant.from('2026-01-01T09:00:00Z')
/** 記録の終了時刻。 */
const endedAt = Temporal.Instant.from('2026-01-01T10:00:00Z')

it('[利用者所有 1] 本人がプロジェクトを登録すると本人の一覧に追加されます', () => {
  const user = new User('user-a')
  const project = user.registerProject('開発')
  should.exist(project.id)
  project.name.should.equal('開発')
  user.projects.should.toStrictEqual([project])
})

it('[利用者所有 2] 本人のプロジェクトで開始して終了すると所属と開始終了時刻が保持されます', () => {
  const user = new User('user-a')
  const project = user.registerProject('開発')
  const started = user.startRecording(startedAt, project)
  user.endRecording(started, endedAt)
  should.exist(project.id)
  user.timeRecords().should.have.length(1)
  user.timeRecords()[0].should.toMatchObject({ project: { id: project.id }, startedAt, endedAt })
})

it('[利用者所有 3] 他の利用者のプロジェクトでは記録を開始できません', () => {
  const user = new User('user-a')
  const other = new User('user-b')
  const project = other.registerProject('他人')
  expect(() => user.startRecording(startedAt, project)).toThrow(ProjectNotOwnedError)
  expect(user.timeRecords()).toEqual([])
})

it('自分のプロジェクトがあっても他の利用者のプロジェクトでは記録を開始できません', () => {
  const user = new User('user-a')
  user.registerProject('開発')
  const project = new User('user-b').registerProject('開発')

  expect(() => user.startRecording(startedAt, project)).toThrow(ProjectNotOwnedError)

  expect(user.timeRecords()).toEqual([])
})

// [プロジェクトの同一性 4] 本人のプロジェクトかどうかを識別子で確認する例に着手するときに解除します。
it.skip('読み込み直した本人のプロジェクトでも記録を開始できます', () => {
  const user = new User('user-a')
  const project = user.registerProject('開発')

  user.startRecording(startedAt, new Project('開発', project.id))

  user.timeRecords().map(record => record.project?.id).should.deep.equal([project.id])
})

it('別の利用者が記録の終了を要求すると拒否され所有者の一覧では終了時刻は未設定のままです', () => {
  const user = new User('user-a')
  const other = new User('user-b')
  const record = other.startRecording(startedAt)
  expect(() => user.endRecording(record, endedAt)).toThrow(RecordNotOwnedError)
  expect(other.timeRecords()[0]?.endedAt).toBeNull()
})

it.skip('[利用者所有 5] 同じプロジェクトの記録を二重に開始できません（次の Red 着手時に仮入口を切替）', () => {
  const user = createUser('user-a')
  const project = user.registerProject('開発')
  user.startRecording(startedAt, project)
  expect(() => user.startRecording(startedAt, project)).toThrow(AlreadyRecordingError)
  expect(user.timeRecords()).toHaveLength(1)
})

it.skip('[利用者所有 6] 異なるプロジェクトの記録は同時に開始できます（次の Red 着手時に仮入口を切替）', () => {
  const user = createUser('user-a')
  const development = user.registerProject('開発')
  const research = user.registerProject('調査')
  expect(development.id).toBeDefined()
  expect(research.id).toBeDefined()
  expect(development.id).not.toBe(research.id)
  user.startRecording(startedAt, development)
  user.startRecording(startedAt, research)
  expect(user.timeRecords()).toHaveLength(2)
  expect(user.timeRecords().every(record => record.isRecording)).toBe(true)
  expect(user.timeRecords().map(record => record.project?.id)).toEqual(expect.arrayContaining([development.id, research.id]))
})

it.skip('[利用者所有 7] プロジェクト未指定の記録は複数同時に開始できます（次の Red 着手時に仮入口を切替）', () => {
  const user = createUser('user-a')
  user.startRecording(startedAt)
  user.startRecording(startedAt)
  expect(user.timeRecords()).toHaveLength(2)
  expect(user.timeRecords().every(record => record.project === undefined && record.isRecording)).toBe(true)
})

it.skip('[利用者所有 8] 所属付きのプロジェクトと記録を一括追記すると本人の状態に追加されます（次の Red 着手時に仮入口を切替）', () => {
  const user = createUser('user-a')
  const existingProject = user.registerProject('既存')
  const existingRecord = user.startRecording(startedAt, existingProject)
  const projectId = differentProjectId(existingProject.id)
  const recordId = differentRecordId(existingRecord.id)
  const project = new Project('開発', projectId)
  const record = new TimeRecord(recordId, startedAt, endedAt, project)
  user.append([project], [record])
  expect(existingProject.id).toBeDefined()
  expect(user.projects).toHaveLength(2)
  expect(user.projects.map(item => item.id)).toEqual(expect.arrayContaining([existingProject.id, project.id]))
  expect(user.timeRecords()).toHaveLength(2)
  expect(user.timeRecords()).toEqual(expect.arrayContaining([
    expect.objectContaining({ id: existingRecord.id, project: expect.objectContaining({ id: existingProject.id }) }),
    expect.objectContaining({ id: record.id, project: expect.objectContaining({ id: project.id }) }),
  ]))
})

it.skip('[利用者所有 9] 所属付きのプロジェクトと記録で再構築すると本人の状態が置き換わります（次の Red 着手時に仮入口を切替）', () => {
  const user = createUser('user-a')
  const existingProject = user.registerProject('既存')
  const existingRecord = user.startRecording(startedAt, existingProject)
  const projectId = differentProjectId(existingProject.id)
  const recordId = differentRecordId(existingRecord.id)
  const project = new Project('開発', projectId)
  const record = new TimeRecord(recordId, startedAt, endedAt, project)
  user.rebuild([project], [record])
  expect(user.projects.map(item => item.id)).toEqual([projectId])
  expect(user.timeRecords()).toHaveLength(1)
  expect(user.timeRecords()[0]).toMatchObject({ id: recordId, project: { id: projectId } })
})

/**
 * 既存プロジェクトと異なる識別子を返します。
 * @param existingId 既存プロジェクトの識別子。
 * @returns 既存識別子と異なる識別子。
 */
function differentProjectId(existingId: string | undefined): string {
  return existingId === 'project-a' ? 'project-b' : 'project-a'
}

/**
 * 既存記録と異なる識別子を返します。
 * @param existingId 既存記録の識別子。
 * @returns 既存識別子と異なる識別子。
 */
function differentRecordId(existingId: string): string {
  return existingId === 'record-a' ? 'record-b' : 'record-a'
}

/** 利用者の公開操作の仮提案。実装を示すものではありません。 */
interface UserContract extends User {
  /**
   * 本人の状態にデータを追記します。
   * @param projects 追記するプロジェクト。
   * @param records 追記する作業記録。
   */
  append(projects: readonly Project[], records: readonly TimeRecord[]): void
  /**
   * 本人の状態を置き換えます。
   * @param projects 置き換えるプロジェクト。
   * @param records 置き換える作業記録。
   */
  rebuild(projects: readonly Project[], records: readonly TimeRecord[]): void
  /** @returns 本人の作業記録の仮の一覧。 */
  timeRecords(): readonly TimeRecord[]
  /**
   * 本人の記録を開始します。
   * @param at 開始時刻。
   * @param project 本人の所属先。省略時は未指定。
   * @returns 開始した記録の仮の戻り値。
   * @throws ProjectNotOwnedError 他人のプロジェクトを指定した場合の仮の失敗。
   * @throws AlreadyRecordingError 同じプロジェクトで二重開始した場合の仮の失敗。
   */
  startRecording(at: Temporal.Instant, project?: Project): TimeRecord
  /**
   * 本人の記録を終了します。
   * @param record 本人の終了対象の記録。
   * @param at 終了時刻。
   * @returns 終了した記録の仮の戻り値。
   * @throws RecordNotOwnedError 他人の記録を指定した場合の仮の失敗。
   */
  endRecording(record: TimeRecord, at: Temporal.Instant): TimeRecord
}
/**
 * 次の Red 着手時に対象の操作へ置き換える仮入口です。
 * @param id 利用者の識別子。
 * @returns 利用者操作の仮契約。
 * @throws 常に仮入口であることを示すエラー。
 */
function createUser(id: string): UserContract { throw new Error(`利用者 ${id} の仮入口`) }
/** 同じプロジェクトの二重開始を表す仮の失敗型。 */
class AlreadyRecordingError extends Error {}
