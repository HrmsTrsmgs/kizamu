import { beforeEach, test, vi, type Mock } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { getAuthenticatedUser, type IdTokenVerifier } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { arrangeUnidentifiedUser } from './endpointAuthenticationTestSupport.js'

/** 検証に成功した場合に返す利用者。 */
const verifiedUser = new User('verified-user')
/** Bearer方式の場合にだけ呼ばれる本人確認の代役。 */
let verify: Mock<IdTokenVerifier['verify']>

beforeEach(() => {
  verify = vi.fn<IdTokenVerifier['verify']>().mockResolvedValue(verifiedUser)
})

test.each([undefined, 'Basic token'])('Bearer資格情報がない場合（%s）は検証を呼ばずnullを返します', async (
  /** 要求の Authorization ヘッダー。省略された場合は undefined。 */
  authorization
) => {
  await getAuthenticatedUser(authorization, { verify }).should.resolves.toBe(null)
  verify.should.not.toHaveBeenCalled()
})

test.each(['bearer', 'bEaReR'])('Bearer方式の大文字と小文字の違い（%s）にかかわらずトークンの表記を保って検証します', /** @param scheme 大文字と小文字の扱いを検証する Bearer 認証スキームの表記。 */ async scheme => {
  await getAuthenticatedUser(scheme + ' MyToken', { verify }).should.resolves.toBe(verifiedUser)
  verify.should.toHaveBeenCalledWith('MyToken')
})

test('検証で本人が特定されなければBearer認証の利用者もnullです', async () => {
  arrangeUnidentifiedUser(verify)

  await getAuthenticatedUser('Bearer MyToken', { verify }).should.resolves.toBe(null)
  verify.should.toHaveBeenCalledWith('MyToken')
})
