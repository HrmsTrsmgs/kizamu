import { test, vi } from 'vitest'
import { User } from '../../../../../src/backends/node/application/user.js'
import { getAuthenticatedUser } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'

test.each([undefined, 'Basic token'])('Bearer資格情報がない場合（%s）は検証を呼ばずnullを返します', async (authorization) => {
  const verifier = { verify: vi.fn() }

  await getAuthenticatedUser(authorization, verifier).should.resolves.toBe(null)
  verifier.verify.should.not.toHaveBeenCalled()
})

test('大文字と小文字が混在するBearer方式ではトークンの表記を保って検証し、認証済みの利用者を返します', async () => {
  const user = new User('verified-user')
  const verifier = { verify: vi.fn(async () => user) }

  await getAuthenticatedUser('bEaReR MyToken', verifier).should.resolves.toBe(user)
  verifier.verify.should.toHaveBeenCalledWith('MyToken')
})
