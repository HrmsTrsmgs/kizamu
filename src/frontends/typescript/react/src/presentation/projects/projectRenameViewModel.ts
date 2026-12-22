import type { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from './projectGateway'

/** 名前変更の対象と下書きを管理し、選択中のプロジェクトへの変更を要求します。 */
export class ProjectRenameViewModel {
  /** 名前変更要求を送る通信先。 */
  private readonly gateway: ProjectGateway
  /** 名前変更の対象。未選択時は null です。 */
  private selectedProject: Project | null = null
  /** 名前変更の入力欄の下書き。 */
  private draftName = ''

  /**
   * 名前変更の対象が未選択の状態で開始します。
   * @param gateway ログイン中の利用者のプロジェクト通信先。
   */
  constructor(gateway: ProjectGateway) {
    this.gateway = gateway
  }

  /** 名前変更の対象を取得します。対象を選んでいないときは null です。 */
  get targetProject(): Project | null {
    return this.selectedProject
  }

  /** 名前変更の入力欄に表示する下書きを取得します。 */
  get projectName(): string {
    return this.draftName
  }

  /**
   * 指定したプロジェクトの名前変更を開始し、下書きをその現在名にします。
   * @param project 名前変更の対象にするプロジェクト。
   */
  open(project: Project): void {
    this.selectedProject = project
    this.draftName = project.name
  }

  /**
   * 選択中の名前変更対象に対する下書きを更新します。
   * @param name 利用者が入力した名前。
   */
  changeName(name: string): void {
    this.draftName = name
  }

  /**
   * 名前変更の対象を選択した状態で、選択中のプロジェクトと下書きの名前で変更を要求します。
   * @returns 通信先の名前変更要求が完了する Promise。
   */
  rename(): Promise<void> {
    return this.gateway.renameProject(this.selectedProject!, this.draftName)
  }
}
