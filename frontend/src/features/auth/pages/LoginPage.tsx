import { getRouteApi } from '@tanstack/react-router'
import { useMutation } from '@tanstack/react-query'
import { ErrorNote } from '@/components/common/states'
import { SplitLayout } from '@/components/layouts/split-layout'
import { Button } from '@/components/ui/button'

const root = getRouteApi('__root__')

export function LoginPage({ returnTo }: { returnTo?: string | undefined }) {
  const { auth } = root.useRouteContext()
  const signIn = useMutation({ mutationFn: (newAccount: boolean) => auth.signIn({ newAccount, ...(returnTo && { returnTo }) }) })
  return (
    <SplitLayout>
      <div className="grid gap-1.5">
        <h1 className="h1">Sign in</h1>
        <p>Approve the price before work starts, and see what is ready to invoice.</p>
      </div>
      <Button pending={signIn.isPending} onClick={() => signIn.mutate(false)}>Sign in</Button>
      <Button variant="second" pending={signIn.isPending} onClick={() => signIn.mutate(true)}>Create an account</Button>
      <ErrorNote error={signIn.error} />
      <p className="small text-muted">You continue on a secure Microsoft sign-in page, then come back here. Nodbill never sees a password.</p>
    </SplitLayout>
  )
}
