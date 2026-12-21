import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it } from 'vitest'
import { Project, TimeRecord, TimeRecordAlreadyEndedError } from 'kizamu-domain-typescript'

/** 開始時と復元時の記録を同じ識別子で比較するための固定値。 */
const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
/** 記録中・終了済みのいずれの経過時間もここを起点に計算します。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 開始から90分後の時点。終了済みの経過時間の期待値を定めます。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
/** 終了時刻を過ぎた基準時刻と、再終了の候補時刻を兼ねます。 */
const 次の終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')

describe('TimeRecord', () => {
  describe('プロジェクト付きの記録', () => {
    /** 復元した記録とその終了後の記録が同じ所属を持つことを確かめる参照先。 */
    let 開発: Project
    /** 開発に属する未終了の記録を復元し、終了後も所属が保たれるかを確認する対象。 */
    let tested: TimeRecord

    beforeEach(() => {
      開発 = new Project('開発')
      tested = new TimeRecord(記録ID, 開始時刻, null, 開発)
    })

    it('プロジェクト付きの記録を復元すると指定された所属を取得できます', () => {
      tested.should.have.property('project', 開発)
    })

    it('記録中の開始時刻を修正すると識別子と所属を保った記録中の新しい記録が返り元の記録は変わりません', () => {
      /** 開始時刻を15分早めた修正後の時刻。 */
      const 修正後の開始時刻 = 開始時刻.subtract({ minutes: 15 })
      /** 修正によって返された記録。 */
      const 修正後 = tested.correctStartTime(修正後の開始時刻)

      修正後.should.toStrictEqual(new TimeRecord(記録ID, 修正後の開始時刻, null, 開発))
      修正後.isRecording.should.equal(true)
      tested.should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, null, 開発))
      tested.isRecording.should.equal(true)
    })

    it('プロジェクトの記録を終了しても所属は変わりません', () => {
      tested.end(終了時刻).should.have.property('project', 開発)
    })
  })

  it('記録を開始すると、指定した識別子と開始時刻を持つ、終了時刻が未設定の記録が得られます', () => {
    TimeRecord.start(記録ID, 開始時刻).should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, null))
  })

  describe('開始した記録', () => {
    /** 各ケースの開始時点でまだ終了していない記録。 */
    let tested: TimeRecord

    beforeEach(() => {
      tested = TimeRecord.start(記録ID, 開始時刻)
    })

    it('開始した記録は記録中です', () => {
      tested.isRecording.should.equal(true)
    })

    it('記録中の経過時間は、日付をまたいでも開始から指定時刻までの通算時間です', () => {
      /** 日付を一つまたいだ26時間15分後を、記録中の算定時点にします。 */
      const 翌日の基準時刻 = 開始時刻.add({
        /** テストで基準時刻をずらす時間数。 */
        hours: 26,
        /** テストで基準時刻をずらす分数。 */
        minutes: 15
      })

      tested.durationAt(翌日の基準時刻).should.deep.equal(Temporal.Duration.from({
        /** テストで基準時刻をずらす時間数。 */
        hours: 26,
        /** テストで基準時刻をずらす分数。 */
        minutes: 15
      }))
    })

    it('記録を終了すると、元の識別子と開始時刻を保ち、指定時刻を終了時刻とする新しい記録が返されます', () => {
      /** 終了によって新たに返った記録。元の参照と時刻・識別子を比較します。 */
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
    /** 識別子と両端の時刻を指定し、復元時に値が保たれることを確かめる記録。 */
    const tested = new TimeRecord(記録ID, 開始時刻, 終了時刻)

    tested.id.should.equal(記録ID)
    tested.startedAt.should.deep.equal(開始時刻)
    tested.should.have.property('endedAt').that.deep.equal(終了時刻)
  })

  describe('プロジェクト付きの完了記録', () => {
    /** 時刻を修正しても所属が保たれることを確かめる、完了記録の所属先。 */
    let 開発: Project
    /** 開発に属する完了記録。時刻の修正前の状態を保つかも確認します。 */
    let tested: TimeRecord

    beforeEach(() => {
      開発 = new Project('開発')
      tested = new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発)
    })

    it('完了記録の開始時刻を修正すると例外が投げられ元の識別子と時刻と所属は変わりません', () => {
      /** 完了記録の開始時刻の修正を例外アサーションで実行します。 */
      const 修正する = () => tested.correctStartTime(開始時刻.subtract({ minutes: 15 }))

      修正する.should.throw(TimeRecordAlreadyEndedError)
      tested.should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発))
    })

    it('完了記録の修正後の開始と終了が同時刻なら例外が投げられ元の記録は変わりません', () => {
      /** 同時刻への修正を例外アサーションで実行します。 */
      const 修正する = () => tested.correctTimes(終了時刻, 終了時刻)

      修正する.should.throw(RangeError)
      tested.should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発))
      tested.should.have.property('project', 開発)
    })

    it('完了記録の修正後の終了が開始より前なら例外が投げられ元の記録は変わりません', () => {
      /** 終了が開始より前になる修正を例外アサーションで実行します。 */
      const 修正する = () => tested.correctTimes(開始時刻, 開始時刻.subtract({ minutes: 1 }))

      修正する.should.throw(RangeError)
      tested.should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発))
      tested.should.have.property('project', 開発)
    })

    it('完了記録の時刻を修正すると同じ識別子と所属で指定した時刻の記録が返り元の記録は変わりません', () => {
      /** 開始を15分早める修正後の開始時刻。 */
      const 修正後の開始時刻 = 開始時刻.subtract({ minutes: 15 })
      /** 終了を20分遅らせる修正後の終了時刻。 */
      const 修正後の終了時刻 = 終了時刻.add({ minutes: 20 })

      tested.correctTimes(修正後の開始時刻, 修正後の終了時刻)
        .should.toStrictEqual(new TimeRecord(記録ID, 修正後の開始時刻, 修正後の終了時刻, 開発))
      tested.should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発))
    })
  })

  describe('復元した終了済みの記録', () => {
    /** 開始と終了の両方の時刻から復元し、終了後の操作を試す記録。 */
    let tested: TimeRecord
    /** 所属を割り当てる既定のプロジェクト。 */
    let 開発: Project

    beforeEach(() => {
      tested = new TimeRecord(記録ID, 開始時刻, 終了時刻)
      開発 = new Project('開発')
    })

    it('未指定の完了記録を分類すると同じ識別子と時刻で所属を取得できます', () => {
      tested.assignProject(開発).should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発))
    })

    it('完了記録の割り当て先を変えると識別子と時刻を保ち新しいプロジェクトに属します', () => {
      tested = new TimeRecord(記録ID, 開始時刻, 終了時刻, new Project('調査'))

      tested.assignProject(開発).should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発))
    })

    it('完了記録の割り当てを解除すると識別子と時刻を保った未指定の記録になります', () => {
      tested = new TimeRecord(記録ID, 開始時刻, 終了時刻, 開発)

      tested.assignProject(null).should.toStrictEqual(new TimeRecord(記録ID, 開始時刻, 終了時刻))
    })

    it('終了済みの記録は記録中ではありません', () => {
      tested.isRecording.should.equal(false)
    })

    it('終了済みの記録の経過時間は、指定時刻が終了後でも開始から終了までの長さです', () => {
      tested.durationAt(次の終了時刻).should.deep.equal(Temporal.Duration.from({
        /** テストで基準時刻をずらす時間数。 */
        hours: 1,
        /** テストで基準時刻をずらす分数。 */
        minutes: 30
      }))
    })

    it.each([終了時刻, 次の終了時刻])('終了済みの記録を再び終了すると例外が投げられ元の終了時刻は保たれます（%s）', (
      /** すでに終了した記録をもう一度終了させる時刻。 */
      再終了時刻
    ) => {
      /** 例外と元の終了時刻を確認するため、再終了の操作を呼び出しまで遅らせます。 */
      const 終了する = () => tested.end(再終了時刻)

      終了する.should.throw(TimeRecordAlreadyEndedError)
      tested.should.have.property('endedAt').that.deep.equal(終了時刻)
    })
  })
})
