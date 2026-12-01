import { beforeEach, describe, it } from 'vitest'
import { User } from 'kizamu-domain-typescript'

describe('User', () => {
  /** 識別子が一致する場合と異なる場合の両方で、比較の基準にする利用者。 */
  let tested: User

  beforeEach(() => {
    tested = new User('user-a')
  })

  it('利用者を作成すると指定した識別子が設定されます', () => {
    tested.id.should.equal('user-a')
  })

  it('同じ識別子の利用者は構造が一致します', () => {
    tested.should.toStrictEqual(new User('user-a'))
  })

  it('異なる識別子の利用者は構造が一致しません', () => {
    tested.should.not.toStrictEqual(new User('user-b'))
  })
})
