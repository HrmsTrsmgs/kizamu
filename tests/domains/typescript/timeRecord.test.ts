import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it } from 'vitest'
import { Project, TimeRecord, TimeRecordAlreadyEndedError } from 'kizamu-domain-typescript'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 次の終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')

describe('TimeRecord', () => {
  describe('プロジェクト付きの記録', () => {
    let 開発: Project

    beforeEach(() => {
      開発 = new Project('開発')
    })

    it('02-Domain-02 プロジェクト付きの記録を復元すると指定された所属を取得できます', () => {
      const tested = new TimeRecord(記録ID, 開始時刻, null, 開発)

      tested.should.have.property('project', 開発)
    })

    it('02-Domain-04 プロジェクトの記録を終了しても所属は変わりません', () => {
      const tested = new TimeRecord(記録ID, 開始時刻, null, 開発)

      tested.end(終了時刻).should.have.property('project', 開発)
    })
  })

  it('記録を開始すると、指定した識別子と開始時刻を持つ、終了時刻が未設定の記録が得られます', () => {
    TimeRecord.start(記録ID, 開始時刻).should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, null))
  })

  describe('開始した記録', () => {
    let tested: TimeRecord

    beforeEach(() => {
      tested = TimeRecord.start(記録ID, 開始時刻)
    })

    it('開始した記録は記録中です', () => {
      tested.isRecording.should.equal(true)
    })

    it('記録中の経過時間は、日付をまたいでも開始から指定時刻までの通算時間です', () => {
      const 翌日の基準時刻 = 開始時刻.add({ hours: 26, minutes: 15 })

      tested.durationAt(翌日の基準時刻).should.deep.equal(Temporal.Duration.from({ hours: 26, minutes: 15 }))
    })

    it('記録を終了すると、元の識別子と開始時刻を保ち、指定時刻を終了時刻とする新しい記録が返されます', () => {
      const endedRecord = tested.end(終了時刻)

      endedRecord.should.not.equal(tested)
      endedRecord.should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻))
    })

    it('記録を終了しても元の記録の終了時刻は空のままです', () => {
      tested.end(終了時刻)

      tested.should.have.property('endedAt', null)
    })
  })

  it('既存の識別子と開始時刻と終了時刻から記録を復元できます', () => {
    const tested = new TimeRecord(記録ID, 開始時刻, 終了時刻)

    tested.id.should.equal(記録ID)
    tested.startedAt.should.deep.equal(開始時刻)
    tested.should.have.property('endedAt').that.deep.equal(終了時刻)
  })

  describe('復元した終了済みの記録', () => {
    let tested: TimeRecord

    beforeEach(() => {
      tested = new TimeRecord(記録ID, 開始時刻, 終了時刻)
    })

    it('終了済みの記録は記録中ではありません', () => {
      tested.isRecording.should.equal(false)
    })

    it('終了済みの記録の経過時間は、指定時刻が終了後でも開始から終了までの長さです', () => {
      tested.durationAt(次の終了時刻).should.deep.equal(Temporal.Duration.from({ hours: 1, minutes: 30 }))
    })

    it.each([終了時刻, 次の終了時刻])('終了済みの記録を再び終了すると例外が投げられ元の終了時刻は保たれます（%s）', (再終了時刻) => {
      const 終了する = () => tested.end(再終了時刻)

      終了する.should.throw(TimeRecordAlreadyEndedError)
      tested.should.have.property('endedAt').that.deep.equal(終了時刻)
    })
  })
})
