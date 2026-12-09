import { fireEvent, render, screen } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import ProjectTabs from '../../../../../../src/frontends/typescript/react/src/components/projects/ProjectTabs'
import { getAdjacentProjectTabIndex } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectTabsReducer'

describe('ProjectTabs', () => {
  /** 同じ名前の二つのタブのうち、先に並び、初期選択されていない対象。 */
  let 先のプロジェクトA: Project
  /** タブ操作が親に通知したプロジェクト参照の履歴。 */
  let 通知されたプロジェクト: (Project | null)[]
  /** 追加ボタンの押下だけを観測する通知先。 */
  let onAddProject: Mock<() => void>

  beforeEach(() => {
    先のプロジェクトA = new Project('プロジェクトA')
    /** 同名でも後に並ぶ別の実体で、描画時に選択しておく対象。 */
    const 後のプロジェクトA = new Project('プロジェクトA')
    通知されたプロジェクト = []
    onAddProject = vi.fn()

    /** 同名のプロジェクトを含む、表示順のタブ一覧です。 */
    const tabs = [null, 先のプロジェクトA, new Project('プロジェクトB'), 後のプロジェクトA] as const
    render(
      <ProjectTabs
        tabs={tabs}
        selectedProject={後のプロジェクトA}
        getAdjacentTabIndex={(index, direction) => getAdjacentProjectTabIndex(tabs, index, direction)}
        onAddProject={onAddProject}
        onSelectProject={
          /** @param project タブに対応するプロジェクト。「未指定」の場合は null。 */
          project => 通知されたプロジェクト.push(project)}
        hasActiveRecord={() => false}
      />,
    )
  })

  it('プロジェクトタブは未指定を先頭にして登録順に表示します', () => {
    screen.getAllByRole('tab').map(
      /** @param tab 表示名や選択状態を確認するタブ要素。 */
      tab => tab.textContent)
      .should.deep.equal(['未指定', 'プロジェクトA', 'プロジェクトB', 'プロジェクトA'])
  })

  it('未指定と登録済みの全タブに共通のCSSクラスを付けます', () => {
    screen.getAllByRole('tab').filter(
      /** @param tab 表示名や選択状態を確認するタブ要素。 */
      tab => tab.classList.contains('project-tab')).should.have.length(4)
  })

  it('未指定タブだけに未指定用のCSSクラスを付けます', () => {
    screen.getAllByRole('tab').filter(
      /** @param tab 表示名や選択状態を確認するタブ要素。 */
      tab => tab.classList.contains('project-default')).map(
      /** @param tab 表示名や選択状態を確認するタブ要素。 */
      tab => tab.textContent).should.deep.equal(['未指定'])
  })

  it('同名のプロジェクトがある場合も選択中のプロジェクトのタブだけが選択表示になります', () => {
    screen.getAllByRole('tab').map(
      /** @param tab 表示名や選択状態を確認するタブ要素。 */
      tab => tab.getAttribute('aria-selected'))
      .should.deep.equal(['false', 'false', 'false', 'true'])
  })

  it('選択中のプロジェクトタブだけが通常のTabキーの移動順に入ります', () => {
    screen.getAllByRole('tab').map(tab => tab.tabIndex)
      .should.deep.equal([-1, -1, -1, 0])
  })

  it('同名のプロジェクトタブのうち先に登録された方を押すとそのプロジェクトを通知します', () => {
    fireEvent.click(screen.getAllByRole('tab', { name: 'プロジェクトA' })[0])

    通知されたプロジェクト.should.have.length(1)
    通知されたプロジェクト.should.have.property('0', 先のプロジェクトA)
  })

  it('未指定タブを押すと選択なしを通知します', () => {
    fireEvent.click(screen.getByRole('tab', { name: '未指定' }))

    通知されたプロジェクト.should.deep.equal([null])
  })

  it('最後のタブで右矢印を押すと未指定へフォーカスと選択を移します', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[3].focus()

    fireEvent.keyDown(tabs[3], { key: 'ArrowRight' }).should.equal(false)

    tabs[0].should.toHaveFocus()
    通知されたプロジェクト.should.deep.equal([null])
  })

  it('中央のプロジェクトタブで左矢印を押すと直前のプロジェクトへフォーカスと選択を移します', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[2].focus()

    fireEvent.keyDown(tabs[2], { key: 'ArrowLeft' }).should.equal(false)

    tabs[1].should.toHaveFocus()
    通知されたプロジェクト.should.have.length(1)
    通知されたプロジェクト.should.have.property('0', 先のプロジェクトA)
  })

  it('下矢印ではタブのフォーカスや選択を変更しません', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[0].focus()

    fireEvent.keyDown(tabs[0], { key: 'ArrowDown' }).should.equal(true)

    tabs[0].should.toHaveFocus()
    通知されたプロジェクト.should.deep.equal([])
  })

  it('追加ボタンを押すと追加の操作を親へ通知します', () => {
    fireEvent.click(screen.getByRole('button', { name: '追加' }))

    onAddProject.should.have.callCount(1)
  })
})
