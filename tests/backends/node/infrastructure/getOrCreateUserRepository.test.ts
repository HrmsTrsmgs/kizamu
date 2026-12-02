import { expect, test, vi } from 'vitest'
import { getOrCreateUserRepository } from '../../../../src/backends/node/infrastructure/getOrCreateUserRepository.js'

test('初めての利用者の保存先は一度だけ生成してその後も同じ保存先を返します', () => {
  /** 初回取得時に登録する一人分の保存先。 */
  const repository = {}
  /** まだ誰にも保存先を割り当てていないMap。 */
  const repositories = new Map<string, object>()
  /** 保存先の生成回数を確認する生成元。 */
  const createRepository = vi.fn(() => repository)

  getOrCreateUserRepository(repositories, 'first-user', createRepository).should.equal(repository)
  getOrCreateUserRepository(repositories, 'first-user', createRepository).should.equal(repository)

  expect(repositories.get('first-user')).toBe(repository)
  createRepository.should.have.callCount(1)
})

test('別の利用者用の保存先を生成しても既に割り当てた利用者の保存先を維持します', () => {
  /** 一人目に既に割り当てた保存先。 */
  const first = {}
  /** 新しく二人目に割り当てる独立した保存先。 */
  const second = {}
  /** 一人目の保存先だけを登録済みのMap。 */
  const repositories = new Map([['first-user', first]])
  /** 二人目用の保存先を生成する生成元。 */
  const createRepository = vi.fn(() => second)

  getOrCreateUserRepository(repositories, 'second-user', createRepository).should.equal(second)
  getOrCreateUserRepository(repositories, 'first-user', createRepository).should.equal(first)

  expect(repositories.get('first-user')).toBe(first)
  expect(repositories.get('second-user')).toBe(second)
  createRepository.should.have.callCount(1)
})

test('初回の保存先生成が失敗した場合はその利用者を登録しません', () => {
  /** まだ誰にも保存先を割り当てていないMap。 */
  const repositories = new Map<string, object>()
  /** 初回の生成からそのまま伝わることを照合する例外。 */
  const failure = new Error('repository creation failed')
  /** 初回の生成で例外が起きる状態の保存先取得。 */
  const 取得する = () => getOrCreateUserRepository(repositories, 'first-user', () => { throw failure })

  取得する.should.throw(failure)
  repositories.size.should.equal(0)
})
