import { test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { getAuthenticatedUser } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'

test.each([undefined, 'Basic token'])('Bearer資格情報がない場合（%s）は検証を呼ばずnullを返します', async (
  /** 要求の Authorization ヘッダー。省略された場合は undefined。 */
  authorization
) => {
  /** 認証方式が対象外のときに、検証自体を呼ばなかったことを確かめる代役。 */
  const verifier = {
    /** 受け取ったトークンを検証するテスト用の代役。 */
    verify: vi.fn()
  }

  await getAuthenticatedUser(authorization, verifier).should.resolves.toBe(null)
  verifier.verify.should.not.toHaveBeenCalled()
})

test.each(['bearer', 'bEaReR'])('Bearer方式の大文字と小文字の違い（%s）にかかわらずトークンの表記を保って検証します', /** @param scheme 大文字と小文字の扱いを検証する Bearer 認証スキームの表記。 */ async scheme => {
  /** 検証器が識別に成功した場合に、そのまま返されるはずの利用者。 */
  const user = new User('verified-user')
  /** 受け取ったトークンの大文字・小文字と、返す利用者の両方を照合する代役。 */
  const verifier = {
    /** 受け取ったトークンを検証するテスト用の代役。 */
    verify: vi.fn(async () => user)
  }

  await getAuthenticatedUser(scheme + ' MyToken', verifier).should.resolves.toBe(user)
  verifier.verify.should.toHaveBeenCalledWith('MyToken')
})

test('検証で本人が特定されなければBearer認証の利用者もnullです', async () => {
  /** 本人を特定できなかった場合の検証結果を返す代役。 */
  const verifier = {
    /** 受け取ったトークンを検証するテスト用の代役。 */
    verify: vi.fn(async () => null)
  }

  await getAuthenticatedUser('Bearer MyToken', verifier).should.resolves.toBe(null)
  verifier.verify.should.toHaveBeenCalledWith('MyToken')
})
