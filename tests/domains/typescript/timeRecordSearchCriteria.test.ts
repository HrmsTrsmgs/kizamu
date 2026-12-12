import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it } from 'vitest'
import { Project, TimeRecord, TimeRecordSearchCriteria } from 'kizamu-domain-typescript'

/** 検索する期間の始まり。この時刻に開始した記録は期間に含まれます。 */
const 期間の始まり = Temporal.Instant.from('2026-08-01T00:00:00Z')
/** 検索する期間の終わり。この時刻に開始した記録は期間に含まれません。 */
const 期間の終わり = Temporal.Instant.from('2026-08-02T00:00:00Z')
/** 期間の境界から離れた、期間内の開始時刻。 */
const 期間内の時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')

describe('TimeRecordSearchCriteria', () => {
  /** 検索で指定する通常のプロジェクト。 */
  let 開発: Project
  /** 開発とは識別子が異なるプロジェクト。 */
  let 調査: Project
  /** まだ何も絞り込んでいない検索条件。 */
  let tested: TimeRecordSearchCriteria

  beforeEach(() => {
    開発 = new Project('開発', 'development')
    調査 = new Project('調査', 'research')
    tested = new TimeRecordSearchCriteria()
  })

  // 記録検索・TypeScriptのDomain 1: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('条件を指定しない検索は記録に一致します', () => {
    tested.matches(arrangeRecord()).should.equal(true)
  })

  describe('期間の条件', () => {
    // 記録検索・TypeScriptのDomain 2: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('期間の始まりより前に開始した記録は検索に一致しません', () => {
      const 直前の記録 = arrangeRecord({ startedAt: 期間の始まり.subtract({ nanoseconds: 1 }) })

      tested.startedFrom(期間の始まり).matches(直前の記録).should.equal(false)
    })

    // 記録検索・TypeScriptのDomain 3: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('期間の始まりちょうどに開始した記録は検索に一致します', () => {
      tested.startedFrom(期間の始まり).matches(arrangeRecord({ startedAt: 期間の始まり })).should.equal(true)
    })

    // 記録検索・TypeScriptのDomain 4: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('期間の終わりちょうどに開始した記録は検索に一致しません', () => {
      tested.startedBefore(期間の終わり).matches(arrangeRecord({ startedAt: 期間の終わり })).should.equal(false)
    })

    // 記録検索・TypeScriptのDomain 5: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('期間の終わりの直前に開始した記録は期間を過ぎて終了していても検索に一致します', () => {
      const 期間をまたぐ記録 = arrangeRecord({
        startedAt: 期間の終わり.subtract({ nanoseconds: 1 }),
        endedAt: 期間の終わり.add({ hours: 1 }),
      })

      tested.startedBefore(期間の終わり).matches(期間をまたぐ記録).should.equal(true)
    })
  })

  describe('プロジェクトの条件', () => {
    // 記録検索・TypeScriptのDomain 6: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('プロジェクトを指定すると別のプロジェクトの記録は検索に一致しません', () => {
      tested.belongingTo(開発).matches(arrangeRecord({ project: 調査 })).should.equal(false)
    })

    // 記録検索・TypeScriptのDomain 7: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('指定したプロジェクトと識別子が同じなら名前が違っていても記録は検索に一致します', () => {
      const 改名前の開発 = new Project('改名前の開発', 'development')

      tested.belongingTo(開発).matches(arrangeRecord({ project: 改名前の開発 })).should.equal(true)
    })

    // 記録検索・TypeScriptのDomain 8: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('プロジェクトを指定すると所属のない記録は検索に一致しません', () => {
      tested.belongingTo(開発).matches(arrangeRecord({ project: undefined })).should.equal(false)
    })

    // 記録検索・TypeScriptのDomain 9: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('未指定を指定するとプロジェクトに属する記録は検索に一致しません', () => {
      tested.belongingTo(null).matches(arrangeRecord({ project: 開発 })).should.equal(false)
    })

    // 記録検索・TypeScriptのDomain 10: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('未指定を指定すると所属のない記録は検索に一致します', () => {
      tested.belongingTo(null).matches(arrangeRecord({ project: undefined })).should.equal(true)
    })
  })

  describe('期間とプロジェクトの両方の条件', () => {
    /** 期間の両端と開発のプロジェクトをすべて指定した検索条件。 */
    let 期間内の開発: TimeRecordSearchCriteria

    beforeEach(() => {
      期間内の開発 = tested.startedFrom(期間の始まり).startedBefore(期間の終わり).belongingTo(開発)
    })

    // 記録検索・TypeScriptのDomain 11: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('期間内に開始していても別のプロジェクトの記録は検索に一致しません', () => {
      期間内の開発.matches(arrangeRecord({ startedAt: 期間内の時刻, project: 調査 })).should.equal(false)
    })

    // 記録検索・TypeScriptのDomain 12: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('指定したプロジェクトの記録でも期間の前に開始していれば検索に一致しません', () => {
      const 期間前の記録 = arrangeRecord({ startedAt: 期間の始まり.subtract({ hours: 1 }), project: 開発 })

      期間内の開発.matches(期間前の記録).should.equal(false)
    })

    // 記録検索・TypeScriptのDomain 13: このグループのRGRで、この番号のRedに着手するときに解除する。
    it.skip('指定したプロジェクトで期間内に開始した記録は記録中でも検索に一致します', () => {
      const 記録中の記録 = arrangeRecord({ startedAt: 期間内の時刻, endedAt: null, project: 開発 })

      期間内の開発.matches(記録中の記録).should.equal(true)
    })
  })

  // 記録検索・TypeScriptのDomain 14: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('検索条件にプロジェクトを加えても元の検索条件は絞り込まれません', () => {
    tested.belongingTo(開発)

    tested.matches(arrangeRecord({ project: 調査 })).should.equal(true)
  })
})

/**
 * 検索条件と照合する作業記録を用意します。
 * @param overrides 期間内に終了した所属のない記録から変更する、開始時刻・終了時刻・所属。
 * @returns 指定した値以外は、期間内に開始して終了した所属のない記録。
 */
function arrangeRecord({ startedAt = 期間内の時刻, endedAt = startedAt.add({ minutes: 30 }), project }: {
  /** 記録の開始時刻。省略時は期間内の時刻。 */
  startedAt?: Temporal.Instant
  /** 記録の終了時刻。省略時は開始の30分後、null は記録中。 */
  endedAt?: Temporal.Instant | null
  /** 記録の所属先。省略時は所属なし。 */
  project?: Project
} = {}): TimeRecord {
  return new TimeRecord('record', startedAt, endedAt, project)
}
