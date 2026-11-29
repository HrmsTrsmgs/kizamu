import { AuthenticationRequiredError } from '../../presentation/authentication/authenticationRequiredError'

const unauthorizedStatus = 401

export async function requestAuthenticatedJson(path: string, options: RequestInit): Promise<unknown> {
  const response = await fetch(path, options)
  if (response.status === unauthorizedStatus) {
    throw new AuthenticationRequiredError()
  }
  if (!response.ok) {
    throw new Error()
  }
  return response.json()
}
