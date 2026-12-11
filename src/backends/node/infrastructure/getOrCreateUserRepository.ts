/**
 * 利用者識別子に対応する既存の保存先を返し、未登録なら一度だけ保存先を生成して登録します。
 * @template TRepository 利用者ごとに独立して保持する保存先。
 * @param repositories プロバイダー自身が保持する利用者別の保存先。
 * @param userId 保存先の所有者を特定する利用者識別子。
 * @param createRepository 初回の取得時に一人分の空の保存先を生成する関数。
 * @returns 利用者に割り当てられた保存先。登録済みならそのインスタンスを再利用します。
 * @throws 初回の保存先生成に失敗した場合、その利用者を登録せず、元の例外を呼び出し元へ伝えます。
 */
export function getOrCreateUserRepository<TRepository extends object>(
  repositories: Map<string, TRepository>,
  userId: string,
  createRepository: () => TRepository,
): TRepository {
  /** 利用者に対して以前に割り当てた保存先。 */
  const existing = repositories.get(userId)
  if (existing !== undefined) return existing

  /** この利用者が初めて取得するときに新しく割り当てる保存先。 */
  const repository = createRepository()
  repositories.set(userId, repository)
  return repository
}
