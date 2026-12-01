import { test } from 'vitest'
import { Project } from 'kizamu-domain-typescript'

test('プロジェクトを作成すると指定した名前が設定されます', () => {
  const tested = new Project('プロジェクトA')

  tested.name.should.equal('プロジェクトA')
})

test('保存済みプロジェクトを復元すると識別子が保たれます', () => {
  const tested = new Project('開発', 'development')

  tested.should.have.property('id', 'development')
})
