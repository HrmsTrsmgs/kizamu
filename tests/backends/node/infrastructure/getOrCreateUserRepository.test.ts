import { beforeEach, expect, test, vi } from 'vitest'
import { getOrCreateUserRepository } from '../../../../src/backends/node/infrastructure/getOrCreateUserRepository.js'

/** 各テストでは、まだ誰にも保存先を割り当てていない状態から始めます。 */
let repositories: Map<string, object>
/** 新しく保存先を割り当てる場合に生成元が返す保存先。 */
let newRepository: object
/** 保存先の生成回数を観測する生成元。 */
const createRepository = vi.fn<() => object>()

beforeEach(() => {
  repositories = new Map()
  newRepository = {}
  createRepository.mockReset()
  createRepository.mockReturnValue(newRepository)
})

test('初めての利用者の保存先は一度だけ生成してその後も同じ保存先を返します', () => {
  getOrCreateUserRepository(repositories, 'first-user', createRepository).should.equal(newRepository)
  getOrCreateUserRepository(repositories, 'first-user', createRepository).should.equal(newRepository)

  expect(repositories.get('first-user')).toBe(newRepository)
  createRepository.should.have.callCount(1)
})

test('別の利用者用の保存先を生成しても既に割り当てた利用者の保存先を維持します', () => {
  /** 一人目に既に割り当てた保存先。 */
  const first = arrangeAssignedRepository('first-user')

  getOrCreateUserRepository(repositories, 'second-user', createRepository).should.equal(newRepository)
  getOrCreateUserRepository(repositories, 'first-user', createRepository).should.equal(first)

  expect(repositories.get('first-user')).toBe(first)
  expect(repositories.get('second-user')).toBe(newRepository)
  createRepository.should.have.callCount(1)
})

/**
 * 指定した利用者に新規生成先と異なる保存先を割り当てておきます。
 * @param userId 既存の保存先を持つ利用者の識別子。
 * @returns 既定の生成結果とは異なる、割り当て済みの保存先。
 */
function arrangeAssignedRepository(userId: string) {
  /** 既に割り当てた保存先。 */
  const assigned = {}
  repositories.set(userId, assigned)
  return assigned
}

test('初回の保存先生成が失敗した場合はその利用者を登録しません', () => {
  /** 初回の生成からそのまま伝わることを照合する例外。 */
  const failure = arrangeRepositoryCreationFailure()
  /** 初回の生成で例外が起きる状態の保存先取得。 */
  const 取得する = () => getOrCreateUserRepository(repositories, 'first-user', createRepository)

  取得する.should.throw(failure)
  repositories.size.should.equal(0)
})

/**
 * 新しい保存先の取得が例外で失敗する状態を用意します。
 * @returns 生成時に送出するものと同一の例外。
 */
function arrangeRepositoryCreationFailure() {
  /** 保存先の生成時に送出する例外。 */
  const failure = new Error('repository creation failed')
  createRepository.mockImplementation(() => { throw failure })
  return failure
}
