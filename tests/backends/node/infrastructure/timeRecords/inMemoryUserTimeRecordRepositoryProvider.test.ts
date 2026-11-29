import { beforeEach, describe, test } from 'vitest'
import { TimeRecord, User } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecordRepository.js'
import { InMemoryUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'

const 利用者 = new User('first-user')
const 別の利用者 = new User('second-user')
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 記録 = TimeRecord.start('record', 開始時刻)
let tested: InMemoryUserTimeRecordRepositoryProvider

beforeEach(() => {
  tested = new InMemoryUserTimeRecordRepositoryProvider()
})

test('記録のない利用者の保存先を取得すると空の一覧が得られます', () => {
  tested.for(利用者).all().should.toStrictEqual([])
})

describe('利用者の記録を保存したとき', () => {
  beforeEach(() => {
    tested.for(利用者).add(記録)
  })

  test('同じ識別子の利用者の保存先を取得すると、既に保存した記録を取得できます', () => {
    tested.for(new User(利用者.id)).all().should.toStrictEqual([記録])
  })

  test('別の利用者の保存先には、本人の記録が入りません', () => {
    tested.for(別の利用者).all().should.toStrictEqual([])
  })

  describe('別の利用者にも記録があるとき', () => {
    const 別の利用者の記録 = TimeRecord.start('other-record', 開始時刻)

    beforeEach(() => {
      tested.for(別の利用者).add(別の利用者の記録)
    })

    test('それぞれの保存先から本人の記録だけを取得できます', () => {
      tested.for(利用者).all().should.toStrictEqual([記録])
      tested.for(別の利用者).all().should.toStrictEqual([別の利用者の記録])
    })

    test('自分の記録を持つ利用者でも他人の記録は更新できず本人の保存先でのみ更新できます', () => {
      const 終了時刻 = 開始時刻.add({ hours: 1 })
      const 他人の記録を更新する = () => tested.for(別の利用者).update(記録.id, record => record.end(終了時刻))

      他人の記録を更新する.should.throw(TimeRecordNotFoundError)
      tested.for(別の利用者).all().should.toStrictEqual([別の利用者の記録])
      tested.for(利用者).all().should.toStrictEqual([記録])

      const 終了済みの記録 = tested.for(利用者).update(記録.id, record => record.end(終了時刻))

      tested.for(利用者).all().should.toStrictEqual([終了済みの記録])
      終了済みの記録.should.have.property('endedAt').that.deep.equal(終了時刻)
    })
  })
})
