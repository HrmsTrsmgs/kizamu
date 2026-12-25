import { Temporal } from 'temporal-polyfill'
import { assert, expect, it } from 'vitest'
import { Project, TimeRecord, User } from 'kizamu-domain-typescript'

/** 記録の開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 記録の終了時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')

// [利用者の読み込み 1] 直近に削除した記録を取得する例に着手するときに、仮入口を User の公開プロパティへ置き換えて解除します。
it.skip('記録を削除すると直近に削除した記録としてその記録を取得できます', () => {
  const tested = new User('user-a')
  const 記録 = tested.startRecording(開始時刻)

  tested.deleteRecord(記録)

  expect(lastDeletedRecordOf(tested)).toBe(記録)
})

// [利用者の読み込み 2] 元に戻した記録を対象から外すことを守るテストとして解除します。先に1を解除します。
it.skip('削除した記録を元に戻すと直近に削除した記録はなくなります', () => {
  const tested = new User('user-a')
  const 記録 = tested.startRecording(開始時刻)
  tested.deleteRecord(記録)

  tested.restoreRecord(記録)

  expect(lastDeletedRecordOf(tested)).toBeNull()
})

// [利用者の読み込み 3] 保存した内容から利用者を組み立てる例に着手するときに、仮入口を User のコンストラクターへ置き換えて解除します。
it.skip('保存した内容から利用者を組み立てると本人のプロジェクトと記録が一覧に現れます', () => {
  const 開発 = new Project('開発', 'development')
  const 記録 = new TimeRecord('record-a', 開始時刻, 終了時刻, 開発)

  const tested = loadUser('user-a', [開発], [記録], null)

  tested.projects.should.toStrictEqual([開発])
  tested.timeRecords().should.toStrictEqual([記録])
})

// [利用者の読み込み 4] 直近に削除した記録も含めて組み立てる例に着手するときに、仮入口を User のコンストラクターへ置き換えて解除します。先に1と3を解除します。
it.skip('保存した内容から組み立てた利用者でも直近に削除した記録を元に戻せます', () => {
  const 削除した記録 = new TimeRecord('record-a', 開始時刻, 終了時刻)
  const tested = loadUser('user-a', [], [], 削除した記録)
  const 取得した記録 = lastDeletedRecordOf(tested)
  assert.isNotNull(取得した記録)

  tested.restoreRecord(取得した記録)

  tested.timeRecords().should.toStrictEqual([削除した記録])
})

/**
 * 保存した内容から利用者を組み立てる、User のコンストラクターの仮入口です。公開APIの提案であり実装ではありません。
 * @param id 利用者の識別子。
 * @param projects 本人が登録したプロジェクト。
 * @param records 本人の一覧にある作業記録。
 * @param lastDeletedRecord 本人が直近に削除した作業記録。ない場合は null。
 * @returns 保存した内容を持つ利用者。
 * @throws 常に仮入口であることを示すエラー。
 */
const loadUser: (
  id: string,
  projects: readonly Project[],
  records: readonly TimeRecord[],
  lastDeletedRecord: TimeRecord | null,
) => User = () => { throw new Error('利用者の組み立ての仮入口') }

/**
 * 本人が直近に削除した作業記録を取得する、User の読み取り専用プロパティ lastDeletedRecord の仮入口です。
 * @param user 直近に削除した記録を調べる利用者。
 * @returns 直近に削除した作業記録。ない場合は null。
 * @throws 常に仮入口であることを示すエラー。
 */
const lastDeletedRecordOf: (user: User) => TimeRecord | null = () => { throw new Error('直近に削除した記録の仮入口') }
