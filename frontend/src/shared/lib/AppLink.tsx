import { Link } from '@tanstack/react-router'
import type { AnchorHTMLAttributes, ComponentType, ReactNode } from 'react'

type LooseLinkProps = Omit<AnchorHTMLAttributes<HTMLAnchorElement>, 'href'> & {
  to: string
  search?: Record<string, unknown>
  params?: Record<string, string>
  activeOptions?: { exact?: boolean }
  activeProps?: Record<string, unknown>
  children?: ReactNode
}

/** TanStack Router Link with loose typing so shared components do not depend on the concrete route tree. */
export const AppLink = Link as unknown as ComponentType<LooseLinkProps>
