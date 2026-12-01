import { fireEvent, render, screen } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import ProjectTabs from '../../../../../src/frontends/react/src/components/projects/ProjectTabs'

describe('ProjectTabs', () => {
  let 先のプロジェクトA: Project
  let 後のプロジェクトA: Project
  let 通知されたプロジェクト: (Project | undefined)[]
  let onAddProject: Mock<() => void>

  beforeEach(() => {
    先のプロジェクトA = new Project('プロジェクトA')
    後のプロジェクトA = new Project('プロジェクトA')
    通知されたプロジェクト = []
    onAddProject = vi.fn()

    render(
      <ProjectTabs
        projects={[先のプロジェクトA, new Project('プロジェクトB'), 後のプロジェクトA]}
        selectedProject={後のプロジェクトA}
        onAddProject={onAddProject}
        onSelectProject={project => 通知されたプロジェクト.push(project)}
      />,
    )
  })

  it('プロジェクトタブは未指定を先頭にして登録順に表示します', () => {
    screen.getAllByRole('tab').map(tab => tab.textContent)
      .should.deep.equal(['未指定', 'プロジェクトA', 'プロジェクトB', 'プロジェクトA'])
  })

  it('未指定タブだけに未指定用のCSSクラスを付けます', () => {
    const tabs = screen.getAllByRole('tab')
    tabs.filter(tab => tab.classList.contains('project-tab')).should.have.length(4)
    tabs.filter(tab => tab.classList.contains('project-default')).map(tab => tab.textContent).should.deep.equal(['未指定'])
  })

  it('同名のプロジェクトがある場合も選択中のプロジェクトのタブだけが選択表示になります', () => {
    screen.getAllByRole('tab').map(tab => tab.getAttribute('aria-selected'))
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

    通知されたプロジェクト.should.deep.equal([undefined])
  })

  it('最後のタブで右矢印を押すと未指定へフォーカスと選択を移します', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[3].focus()

    fireEvent.keyDown(tabs[3], { key: 'ArrowRight' })

    tabs[0].should.toHaveFocus()
    通知されたプロジェクト.should.deep.equal([undefined])
  })

  it('最初のタブで左矢印を押すと最後のタブへフォーカスと選択を移します', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[0].focus()

    fireEvent.keyDown(tabs[0], { key: 'ArrowLeft' })

    tabs[3].should.toHaveFocus()
    通知されたプロジェクト.should.have.length(1)
    通知されたプロジェクト.should.have.property('0', 後のプロジェクトA)
  })

  it('未指定タブで右矢印を押すと次のプロジェクトへフォーカスと選択を移します', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[0].focus()

    fireEvent.keyDown(tabs[0], { key: 'ArrowRight' })

    tabs[1].should.toHaveFocus()
    通知されたプロジェクト.should.have.property('0', 先のプロジェクトA)
  })

  it('中央のプロジェクトタブで左矢印を押すと直前のプロジェクトへフォーカスと選択を移します', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[2].focus()

    fireEvent.keyDown(tabs[2], { key: 'ArrowLeft' })

    tabs[1].should.toHaveFocus()
    通知されたプロジェクト.should.have.length(1)
    通知されたプロジェクト.should.have.property('0', 先のプロジェクトA)
  })

  it('下矢印ではタブのフォーカスや選択を変更しません', () => {
    const tabs = screen.getAllByRole('tab')
    tabs[0].focus()

    fireEvent.keyDown(tabs[0], { key: 'ArrowDown' })

    tabs[0].should.toHaveFocus()
    通知されたプロジェクト.should.deep.equal([])
  })

  it('追加ボタンを押すと追加の操作を親へ通知します', () => {
    fireEvent.click(screen.getByRole('button', { name: '追加' }))

    onAddProject.should.have.callCount(1)
  })
})
