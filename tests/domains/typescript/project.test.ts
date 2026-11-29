import { test } from 'vitest'
import { Project } from 'kizamu-domain-typescript'

test('プロジェクトを作成すると指定した名前が設定されます', () => {
  const tested = new Project('プロジェクトA')

  tested.name.should.equal('プロジェクトA')
})
