import { beforeEach, test, vi, type Mock } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecordOperations } from '../../../../src/backends/node/application/timeRecordOperations.js'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../../../src/backends/node/application/timeRecordRepository.js'
import { InMemoryUserTimeRecordRepositoryProvider } from '../../../../src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'
import { TimeRecordOperationsFactory } from '../../../../src/backends/node/application/timeRecordOperationsFactory.js'
import { User } from 'kizamu-domain-typescript'
import { InMemoryTimeRecordRepository } from '../../../../src/backends/node/infrastructure/timeRecords/inMemoryTimeRecordRepository.js'

const 操作時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')

let createRepository: Mock<() => TimeRecordRepository>
let tested: TimeRecordOperationsFactory
let 本人の記録: TimeRecordOperations
let 別の利用者の記録: TimeRecordOperations

beforeEach(() => {
  let nextId = 1
  createRepository = vi.fn(() => new InMemoryTimeRecordRepository())
  tested = new TimeRecordOperationsFactory(
    new InMemoryUserTimeRecordRepositoryProvider(createRepository),
    () => String(nextId++),
    () => 操作時刻,
  )
  本人の記録 = tested.for(new User('first-user'))
  別の利用者の記録 = tested.for(new User('second-user'))
})

test('記録のない利用者が一覧を取得すると、保存先を作らず空の一覧を返します', () => {
  本人の記録.getRecords().should.toStrictEqual([])
  createRepository.should.not.toHaveBeenCalled()
})

test('記録のない利用者が終了を要求すると、保存先を作らずTimeRecordNotFoundErrorを投げます', () => {
  const 終了する = () => 本人の記録.end('missing')

  終了する.should.throw(TimeRecordNotFoundError)
  createRepository.should.not.toHaveBeenCalled()
})

test('二人が交互に開始すると、それぞれの一覧に本人の記録が開始順で並びます', () => {
  const 最初の記録 = 本人の記録.start()
  const 別の利用者が開始した記録 = 別の利用者の記録.start()
  const 次の記録 = tested.for(new User('first-user')).start()

  本人の記録.getRecords().should.toStrictEqual([最初の記録, 次の記録])
  別の利用者の記録.getRecords().should.toStrictEqual([別の利用者が開始した記録])
})

test('記録を持つ利用者が他人の記録の終了を要求すると不在が通知され、本人だけが終了できます', () => {
  const 記録 = 本人の記録.start()
  別の利用者の記録.start()

  const 他人の記録を終了する = () => 別の利用者の記録.end(記録.id)

  他人の記録を終了する.should.throw(TimeRecordNotFoundError)
  本人の記録.getRecords().should.toStrictEqual([記録])
  const 終了した記録 = 本人の記録.end(記録.id)
  終了した記録.should.have.property('endedAt').that.deep.equals(操作時刻)
  本人の記録.getRecords().should.toStrictEqual([終了した記録])
})
