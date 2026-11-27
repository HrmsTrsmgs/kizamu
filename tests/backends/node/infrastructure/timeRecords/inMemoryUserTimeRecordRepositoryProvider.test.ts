import { beforeEach, describe, test, vi, type Mock } from 'vitest'
import { TimeRecord, User } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecordRepository } from '../../../../../src/backends/node/application/timeRecordRepository.js'
import { InMemoryTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryTimeRecordRepository.js'
import { InMemoryUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'

const 利用者 = new User('first-user')
const 別の利用者 = new User('second-user')
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 記録 = TimeRecord.start('record', 開始時刻)
let createRepository: Mock<() => TimeRecordRepository>
let tested: InMemoryUserTimeRecordRepositoryProvider

beforeEach(() => {
  createRepository = vi.fn(() => new InMemoryTimeRecordRepository())
  tested = new InMemoryUserTimeRecordRepositoryProvider(createRepository)
})

test('記録のない利用者の保存先を参照しても、保存先を新しく作りません', () => {
  const result = { repository: tested.find(利用者) }

  result.should.have.property('repository', undefined)
  createRepository.should.not.toHaveBeenCalled()
})

test('利用者の保存先がまだなければ、空の保存先を作成します', () => {
  tested.getOrCreate(利用者).all().should.toStrictEqual([])
  createRepository.should.have.callCount(1)
})

describe('利用者の記録を保存したとき', () => {
  beforeEach(() => {
    tested.getOrCreate(利用者).add(記録)
  })

  test('同じ識別子の利用者に対しては、保存先を新しく作らず既存の記録を返します', () => {
    tested.getOrCreate(new User(利用者.id)).all().should.toStrictEqual([記録])
    createRepository.should.have.callCount(1)
  })

  test('同じ識別子の利用者の保存先を参照すると、既に保存した記録を取得できます', () => {
    const result = { records: tested.find(new User(利用者.id))?.all() }

    result.should.toStrictEqual({ records: [記録] })
    createRepository.should.have.callCount(1)
  })

  test('別の利用者の保存先には、本人の記録が入りません', () => {
    tested.getOrCreate(別の利用者).all().should.toStrictEqual([])
    createRepository.should.have.callCount(2)
  })
})
