import { useSuspenseQuery } from '@tanstack/react-query'
import { Link, useRouterState } from '@tanstack/react-router'
import { ChevronRight, ChevronsUpDown, Folder, House, LayoutDashboard, ListChecks, LogOut, Menu, MessageSquare, Plus, ReceiptText, User, Users, X, type LucideIcon } from 'lucide-react'
import { Dialog } from 'radix-ui'
import { useState, type ReactNode } from 'react'
import { Logo } from '@/assets/logo'
import { AgencyTile, PersonAvatar } from '@/components/common/avatar'
import { ThemeMenu } from '@/components/common/theme-menu'
import { canDoWork, canManageProjects, isCustomer, roleNames, seesAllProjects, seesInvoices } from '@/types/role'
import { useSession } from '../hooks/useSession'
import { meQuery, organizationQuery } from '../queries/organization.queries'

const itemStyle =
  'flex min-h-12 items-center gap-3.5 rounded-xl px-3.5 font-semibold text-muted hover:bg-quiet aria-[current=page]:bg-okbg aria-[current=page]:text-ok'

/** Side menu and top bar. Only shows pages that work today. */
export function WorkspaceShell({ organizationId, children }: { organizationId: string; children: ReactNode }) {
  const [open, setOpen] = useState(false)
  const path = useRouterState({ select: (state) => state.location.pathname })
  const [menuPath, setMenuPath] = useState(path)
  if (menuPath !== path) {
    setMenuPath(path)
    setOpen(false)
  }
  return (
    <div className="lg:grid lg:grid-cols-[264px_minmax(0,1fr)]">
      <a href="#main" className="fixed top-2 left-2 z-50 -translate-y-20 rounded-xl bg-act px-4 py-3 text-on focus:translate-y-0">Skip to content</a>
      <aside className="sticky top-0 h-dvh border-r border-line bg-side max-lg:hidden"><SideMenu organizationId={organizationId} /></aside>
      <div className="min-w-0">
        <header className="flex h-[68px] items-center justify-between border-b border-line bg-side px-4 lg:px-10">
          <PageName organizationId={organizationId} path={path} />
          <Logo className="lg:hidden" />
          <div className="flex items-center gap-1">
            <ThemeMenu />
            <Dialog.Root open={open} onOpenChange={setOpen}>
              <Dialog.Trigger aria-label="Menu" className="grid size-11 place-items-center rounded-xl hover:bg-quiet lg:hidden"><Menu aria-hidden="true" size={22} /></Dialog.Trigger>
              <Dialog.Portal>
                <Dialog.Overlay className="fixed inset-0 z-30 bg-shade" />
                <Dialog.Content aria-describedby={undefined} className="fixed inset-y-0 left-0 z-40 w-[300px] max-w-[85vw] bg-side">
                  <Dialog.Title className="sr-only">Menu</Dialog.Title>
                  <SideMenu organizationId={organizationId} />
                  <Dialog.Close aria-label="Close menu" className="absolute top-3 right-3 grid size-11 place-items-center rounded-xl hover:bg-quiet"><X aria-hidden="true" size={20} /></Dialog.Close>
                </Dialog.Content>
              </Dialog.Portal>
            </Dialog.Root>
          </div>
        </header>
        <main id="main" tabIndex={-1} className="mx-auto max-w-[1184px] px-4 py-8 outline-none sm:px-10 sm:py-9">{children}</main>
      </div>
    </div>
  )
}

const sections: Record<string, string> = { customers: 'Customers', projects: 'Projects', requests: 'Requests', overview: 'Overview', 'my-work': 'My work', invoicing: 'Invoicing', team: 'Team', portal: 'Home' }

function PageName({ organizationId, path }: { organizationId: string; path: string }) {
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const section = sections[path.split('/')[2] ?? '']
  return (
    <p className="flex items-center gap-2 text-muted max-lg:hidden">
      {organization.name}
      {section && <><ChevronRight aria-hidden="true" size={16} /><strong className="font-semibold text-ink">{section}</strong></>}
    </p>
  )
}

function SideMenu({ organizationId }: { organizationId: string }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const { data: organization } = useSuspenseQuery(organizationQuery(organizationId))
  const { signOut } = useSession()
  const params = { organizationId }
  const count = organization.projectCount
  const agency = (
    <>
      <AgencyTile id={organization.id} name={organization.name} />
      <span className="min-w-0 flex-1">
        <span className="block font-bold wrap-anywhere">{organization.name}</span>
        <span className="small block text-muted">{me.organizations.length > 1 ? 'Switch organization' : `${count} ${count === 1 ? 'project' : 'projects'}`}</span>
      </span>
    </>
  )
  const agencyStyle = 'flex items-center gap-3 rounded-2xl border border-line p-3'
  return (
    <div className="flex h-full flex-col overflow-y-auto p-3.5">
      <Logo className="mx-2.5 mt-2.5 mb-5 self-start" />
      {me.organizations.length > 1 ? (
        <Link to="/select-organization" className={`${agencyStyle} hover:bg-quiet`}>{agency}<ChevronsUpDown aria-hidden="true" size={18} /></Link>
      ) : (
        <div className={agencyStyle}>{agency}</div>
      )}
      <nav aria-label="Workspace" className="mt-5 grid gap-1">
        <p className="small px-3.5 pb-1 font-semibold text-muted">Workspace</p>
        {canManageProjects(organization.role) && (
          <Link to="/$organizationId/overview" params={params} className={itemStyle}><Item icon={LayoutDashboard} label="Overview" /></Link>
        )}
        {canDoWork(organization.role) && (
          <Link to="/$organizationId/my-work" params={params} className={itemStyle}><Item icon={ListChecks} label="My work" /></Link>
        )}
        {canManageProjects(organization.role) && (
          <Link to="/$organizationId/customers" params={params} className={itemStyle}><Item icon={Users} label="Customers" /></Link>
        )}
        {isCustomer(organization.role) ? (
          <Link to="/$organizationId/portal" params={params} className={itemStyle}><Item icon={House} label="Home" /></Link>
        ) : (
          <Link to="/$organizationId/projects" params={params} className={itemStyle}><Item icon={Folder} label="Projects" /></Link>
        )}
        <Link to="/$organizationId/requests" params={params} className={itemStyle}><Item icon={MessageSquare} label="Requests" /></Link>
        {seesInvoices(organization.role) && (
          <Link to="/$organizationId/invoicing" params={params} className={itemStyle}><Item icon={ReceiptText} label="Invoicing" /></Link>
        )}
        {seesAllProjects(organization.role) && (
          <Link to="/$organizationId/team" params={params} className={itemStyle}><Item icon={User} label="Team" /></Link>
        )}
      </nav>
      <div className="mt-auto grid gap-2 border-t border-line pt-4">
        <div className="flex items-center gap-3 px-2">
          <PersonAvatar name={me.name} className="size-9" />
          <div className="min-w-0">
            <p className="font-bold wrap-anywhere">{me.name}</p>
            <p className="small text-muted">{organization.customerName ?? roleNames[organization.role]}</p>
          </div>
        </div>
        {!me.organizations.some(({ role }) => role === 'owner') && (
          <Link to="/new-organization" className={itemStyle}><Item icon={Plus} label="Create my organization" /></Link>
        )}
        <button type="button" className={itemStyle} onClick={() => void signOut()}><Item icon={LogOut} label="Sign out" /></button>
      </div>
    </div>
  )
}

const Item = ({ icon: Icon, label }: { icon: LucideIcon; label: string }) => <><Icon aria-hidden="true" size={19} />{label}</>
