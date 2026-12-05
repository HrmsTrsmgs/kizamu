import { Project } from 'kizamu-domain-typescript'
import { expect, test } from 'vitest'
import { toProjectResponse } from '../../../../../src/backends/node/api/projects/projectResponse.js'

test('識別子があるプロジェクトは名前と識別子を持つJSONに変換します', () => {
  expect(toProjectResponse(new Project('review', 'project'))).toStrictEqual({ name: 'review', id: 'project' })
})

test('識別子がないプロジェクトのJSONではidを省略します', () => {
  expect(JSON.parse(JSON.stringify(toProjectResponse(new Project('review'))))).toStrictEqual({ name: 'review' })
})
