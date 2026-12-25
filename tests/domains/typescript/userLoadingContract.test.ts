import { Temporal } from 'temporal-polyfill'
import { expect, it } from 'vitest'
import { Project, TimeRecord, User } from 'kizamu-domain-typescript'

/** 記録の開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 記録の終了時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')

it('記録を削除すると直近に削除した記録としてその記録を取得できます', () => {
  const tested = new User('user-a')
  const 記録 = tested.startRecording(開始時刻)

  tested.deleteRecord(記録)

  expect(tested.lastDeletedRecord).toBe(記録)
})

it('削除した記録を元に戻すと直近に削除した記録はなくなります', () => {
  const tested = new User('user-a')
  const 記録 = tested.startRecording(開始時刻)
  tested.deleteRecord(記録)

  tested.restoreRecord(記録)

  expect(tested.lastDeletedRecord).toBeNull()
})

it('保存した内容から利用者を組み立てると本人のプロジェクトと記録が一覧に現れます', () => {
  const 開発 = new Project('開発', 'development')
  const 記録 = new TimeRecord('record-a', 開始時刻, 終了時刻, 開発)

  const tested = new User('user-a', [開発], [記録], null)

  tested.projects.should.toStrictEqual([開発])
  tested.timeRecords().should.toStrictEqual([記録])
})

it('保存した内容から利用者を組み立てると直近に削除した記録を取得できます', () => {
  const 削除した記録 = new TimeRecord('record-a', 開始時刻, 終了時刻)

  const tested = new User('user-a', [], [], 削除した記録)

  expect(tested.lastDeletedRecord).toBe(削除した記録)
})
