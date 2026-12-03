import { Project } from 'kizamu-domain-typescript'
import { test } from 'vitest'
import { toProjectResponse } from '../../../../../src/backends/node/api/projects/projectResponse.js'

test('識別子があるプロジェクトは名前と識別子を持つJSONに変換します', () => {
  JSON.stringify(toProjectResponse(new Project('review', 'project'))).should.equal('{"name":"review","id":"project"}')
})

test('識別子がないプロジェクトのJSONではidを省略します', () => {
  JSON.stringify(toProjectResponse(new Project('review'))).should.equal('{"name":"review"}')
})
