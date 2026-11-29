import { test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { getAuthenticatedUser } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'

test.each([undefined, 'Basic token'])('Bearer資格情報がない場合（%s）は検証を呼ばずnullを返します', async (authorization) => {
  const verifier = { verify: vi.fn() }

  await getAuthenticatedUser(authorization, verifier).should.resolves.toBe(null)
  verifier.verify.should.not.toHaveBeenCalled()
})

test.each(['bearer', 'bEaReR'])('Bearer方式の大文字と小文字の違い（%s）にかかわらずトークンの表記を保って検証します', async scheme => {
  const user = new User('verified-user')
  const verifier = { verify: vi.fn(async () => user) }

  await getAuthenticatedUser(scheme + ' MyToken', verifier).should.resolves.toBe(user)
  verifier.verify.should.toHaveBeenCalledWith('MyToken')
})

test('検証で本人が特定されなければBearer認証の利用者もnullです', async () => {
  const verifier = { verify: vi.fn(async () => null) }

  await getAuthenticatedUser('Bearer MyToken', verifier).should.resolves.toBe(null)
  verifier.verify.should.toHaveBeenCalledWith('MyToken')
})
