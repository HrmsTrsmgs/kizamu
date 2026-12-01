import { test } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { InMemoryUserProjectRepositoryProvider } from '../../../../../src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'

test('同じ識別子の利用者には同じ保存先が提供されます', () => {
  /** 識別子が等しい二つの利用者から同じ保存先を取得できるかを調べるプロバイダー。 */
  const tested = new InMemoryUserProjectRepositoryProvider()
  /** 同じ識別子で別の利用者インスタンスを作るときの基準。 */
  const 本人 = new User('first-user')

  tested.for(本人).should.equal(tested.for(new User(本人.id)))
})

test('別の利用者には異なる保存先が提供されます', () => {
  /** 異なる利用者に別々の保存先を割り当てるかを確認するプロバイダー。 */
  const tested = new InMemoryUserProjectRepositoryProvider()

  tested.for(new User('first-user')).should.not.equal(tested.for(new User('second-user')))
})
