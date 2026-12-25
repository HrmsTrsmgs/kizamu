import { assert, expect, it } from 'vitest'
import { type Project, type TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

/** 記録の開始時刻。 */
const startedAt = Temporal.Instant.from('2026-01-01T09:00:00Z')
/** 記録の終了時刻。 */
const endedAt = Temporal.Instant.from('2026-01-01T10:00:00Z')

it.skip('[利用者保存 1] 未保存の利用者を復元すると本人の状態は空です（次の Red 着手時に仮入口を切替）', async () => {
  const fixture = createFixture()
  const user = await fixture.openSession().getAsync('user-a')
  expect(user.projects).toEqual([])
  expect(user.timeRecords).toEqual([])
})

it.skip('[利用者保存 2] 複数の変更を一度保存するとプロジェクトと記録の所属が復元されます（次の Red 着手時に仮入口を切替）', async () => {
  const fixture = createFixture()
  const session = fixture.openSession()
  const user = await session.getAsync('user-a')
  const project = user.registerProject('開発')
  user.registerProject('調査')
  const record = user.startRecording(startedAt, project)
  user.endRecording(record, endedAt)
  expect(await session.saveAsync(user)).toBe(true)
  const restored = await fixture.openSession().getAsync('user-a')
  const restoredProject = restored.projects.find(item => item.name === '開発')
  expect(restored.projects).toHaveLength(2)
  expect(project.id).toBeDefined()
  expect(restoredProject?.id).toBe(project.id)
  expect(restored.timeRecords).toHaveLength(1)
  expect(restored.timeRecords[0]).toMatchObject({ project: { id: restoredProject?.id }, startedAt, endedAt })
})

it.skip('[利用者保存 3] 本人の変更を保存しても他の利用者のプロジェクトと記録は変わりません（次の Red 着手時に仮入口を切替）', async () => {
  const fixture = createFixture()
  const otherSession = fixture.openSession()
  const other = await otherSession.getAsync('user-b')
  const otherProject = other.registerProject('他人')
  const otherRecord = other.startRecording(startedAt, otherProject)
  expect(otherProject.id).toBeDefined()
  expect(await otherSession.saveAsync(other)).toBe(true)
  const session = fixture.openSession()
  const user = await session.getAsync('user-a')
  const project = user.registerProject('本人')
  const record = user.startRecording(startedAt, project)
  expect(project.id).toBeDefined()
  expect(await session.saveAsync(user)).toBe(true)
  const restoredOther = await fixture.openSession().getAsync('user-b')
  expect(restoredOther.projects.map(project => project.id)).toEqual([otherProject.id])
  expect(restoredOther.timeRecords).toHaveLength(1)
  expect(restoredOther.timeRecords[0]).toMatchObject({ id: otherRecord.id, project: { id: otherProject.id }, endedAt: null })
  const restoredUser = await fixture.openSession().getAsync('user-a')
  expect(restoredUser.projects.map(item => item.id)).toEqual([project.id])
  expect(restoredUser.timeRecords).toHaveLength(1)
  expect(restoredUser.timeRecords[0]).toMatchObject({ id: record.id, project: { id: project.id }, endedAt: null })
})

it.skip('[利用者保存 4] 復元した利用者の未保存の変更は別セッションの復元結果に現れません（次の Red 着手時に仮入口を切替）', async () => {
  const fixture = createFixture()
  const user = await fixture.openSession().getAsync('user-a')
  user.registerProject('未保存')
  expect((await fixture.openSession().getAsync('user-a')).projects).toEqual([])
})

it.skip('[利用者保存 5] 保存失敗の変更は別セッションの復元結果に現れません（次の Red 着手時に仮入口を切替）', async () => {
  const fixture = createFixture()
  const session = fixture.openSession()
  const user = await session.getAsync('user-a')
  user.registerProject('保存済み')
  expect(await session.saveAsync(user)).toBe(true)
  user.registerProject('保存失敗')
  fixture.rejectNextSave()
  await expect(session.saveAsync(user)).rejects.toThrow(SaveRejectedError)
  expect((await fixture.openSession().getAsync('user-a')).projects.map(project => project.name)).toEqual(['保存済み'])
})

it.skip('[利用者保存 6] 同じ状態から同一プロジェクトを開始すると後の保存は競合となり最初の記録を保持します（次の Red 着手時に仮入口を切替）', async () => {
  const fixture = createFixture()
  const seedSession = fixture.openSession()
  const seed = await seedSession.getAsync('user-a')
  seed.registerProject('開発')
  expect(await seedSession.saveAsync(seed)).toBe(true)
  const firstSession = fixture.openSession()
  const secondSession = fixture.openSession()
  const first = await firstSession.getAsync('user-a')
  const second = await secondSession.getAsync('user-a')
  const firstProject = first.projects[0]
  const secondProject = second.projects[0]
  if (!firstProject || !secondProject) throw new Error('登録したプロジェクトが復元されません')
  const firstRecord = first.startRecording(startedAt, firstProject)
  expect(firstProject.id).toBeDefined()
  second.startRecording(startedAt, secondProject)
  expect(await firstSession.saveAsync(first)).toBe(true)
  expect(await secondSession.saveAsync(second)).toBe(false)
  const restored = await fixture.openSession().getAsync('user-a')
  expect(restored.timeRecords).toHaveLength(1)
  expect(restored.timeRecords[0]).toMatchObject({ id: firstRecord.id, project: { id: firstProject.id }, endedAt: null })
})

it.skip('[利用者保存 7] 同じ状態から異なる変更を保存すると後の変更が先の変更を消しません（戻り値は仮例、次の Red で切替）', async () => {
  const fixture = createFixture()
  const firstSession = fixture.openSession()
  const secondSession = fixture.openSession()
  const first = await firstSession.getAsync('user-a')
  const second = await secondSession.getAsync('user-a')
  first.registerProject('開発')
  second.registerProject('調査')
  expect(await firstSession.saveAsync(first)).toBe(true)
  if (!await secondSession.saveAsync(second)) {
    const retrySession = fixture.openSession()
    const retry = await retrySession.getAsync('user-a')
    retry.registerProject('調査')
    expect(await retrySession.saveAsync(retry)).toBe(true)
  }
  const restored = await fixture.openSession().getAsync('user-a')
  expect(restored.projects).toHaveLength(2)
  expect(restored.projects.map(project => project.name)).toEqual(expect.arrayContaining(['開発', '調査']))
})

it.skip('[利用者保存 8] 削除した記録を保存すると別のセッションで取り出した本人でも元に戻せます（[利用者の読み込み 4] の解除後、次の Red 着手時に仮入口を切替）', async () => {
  const fixture = createFixture()
  const session = fixture.openSession()
  const user = await session.getAsync('user-a')
  const record = user.startRecording(startedAt, user.registerProject('開発'))
  user.deleteRecord(record)
  expect(await session.saveAsync(user)).toBe(true)
  const loaded = await fixture.openSession().getAsync('user-a')
  assert.isNotNull(loaded.lastDeletedRecord)
  loaded.restoreRecord(loaded.lastDeletedRecord)
  expect(loaded.timeRecords).toStrictEqual([record])
})

/** 共有ストアと失敗注入のテスト準備です。 */
interface UserStoreFixture {
  /** @returns 共有ストアに接続する独立した仮のセッション。 */
  openSession(): UserRepositoryProposal
  /** 次の保存を失敗させます。処理途中の失敗や原子性は指定しません。 */
  rejectNextSave(): void
}
/** 利用者単位の保存先の仮提案です。 */
interface UserRepositoryProposal {
  /**
   * 本人の状態を復元します。戻り時に復元が完了します。
   * @param id 復元する本人の識別子。
   * @returns 未保存時は空の本人の状態。
   */
  getAsync(id: string): Promise<UserStateProposal>
  /**
   * 本人の状態を保存します。戻り時に保存または競合判定が完了します。
   * @param user 保存する本人の状態。
   * @returns 保存成功なら true、競合なら false とする未決の仮結果。
   * @throws SaveRejectedError テスト準備で保存失敗を指定した場合の仮の例外。
   */
  saveAsync(user: UserStateProposal): Promise<boolean>
}
/** 保存対象の利用者操作の仮提案です。 */
interface UserStateProposal {
  /** 本人のプロジェクト。 */
  readonly projects: readonly Project[]
  /** 本人の記録。 */
  readonly timeRecords: readonly TimeRecord[]
  /** 本人が直近に削除した記録。ない場合は null。 */
  readonly lastDeletedRecord: TimeRecord | null
  /**
   * プロジェクトを登録します。
   * @param name 登録する名前。
   * @returns 登録したプロジェクトの仮の戻り値。
   */
  registerProject(name: string): Project
  /**
   * 本人のプロジェクトで記録を開始します。
   * @param at 開始時刻。
   * @param project 本人の所属先。
   * @returns 開始した記録の仮の戻り値。
   */
  startRecording(at: Temporal.Instant, project: Project): TimeRecord
  /**
   * 本人の記録を終了します。
   * @param record 終了する本人の記録。
   * @param at 終了時刻。
   * @returns 終了した記録の仮の戻り値。
   */
  endRecording(record: TimeRecord, at: Temporal.Instant): TimeRecord
  /**
   * 本人の記録を一覧から削除し、直近に削除した記録として保持します。
   * @param record 削除する本人の記録。
   */
  deleteRecord(record: TimeRecord): void
  /**
   * 直近に削除した記録を本人の一覧に戻します。
   * @param record 元に戻す、直近に削除した本人の記録。
   */
  restoreRecord(record: TimeRecord): void
}
/**
 * 未実装の保存先とセッションを用意するテスト用の仮入口です。
 * @returns 共有ストアを用意するテスト用の仮の準備。
 * @throws 常に仮入口であることを示すエラー。
 */
function createFixture(): UserStoreFixture { throw new Error('仮入口') }
/** 保存失敗を表す仮の例外です。 */
class SaveRejectedError extends Error {}
