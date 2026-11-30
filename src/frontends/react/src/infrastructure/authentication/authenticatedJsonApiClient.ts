import { AuthenticationRequiredError } from '../../presentation/authentication/authenticationRequiredError'

const unauthorizedStatus = 401

export async function requestAuthenticatedJson(path: string, token: string, options: RequestInit = {}): Promise<unknown> {
  const headers = new Headers(options.headers)
  headers.set('Authorization', `Bearer ${token}`)
  const response = await fetch(path, { ...options, headers })
  if (response.status === unauthorizedStatus) {
    throw new AuthenticationRequiredError()
  }
  if (!response.ok) {
    throw new Error()
  }
  return response.json()
}
