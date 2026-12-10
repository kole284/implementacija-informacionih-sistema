import { createFileRoute, redirect } from '@tanstack/react-router'

export const Route = createFileRoute('/admin/')({
  beforeLoad: () => { throw redirect({ to: '/admin/$sifarnik', params: { sifarnik: 'usluge' } }) },
})
