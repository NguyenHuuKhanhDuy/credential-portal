import { createContext, useContext, useEffect, type ReactNode } from 'react'

type DetailCrumb = { label: string; listTo: string; listLabel: string } | null

type Ctx = { crumb: DetailCrumb; setCrumb: (value: DetailCrumb) => void }

export const DetailCrumbContext = createContext<Ctx>({ crumb: null, setCrumb: () => undefined })

/** Lets a detail page add the last breadcrumb ("Section › List › Record") to the shell topbar while it is mounted. */
export function useDetailCrumb(label: string | undefined, listTo: string, listLabel: string): void {
  const { setCrumb } = useContext(DetailCrumbContext)
  useEffect(() => {
    if (!label) {
      return undefined
    }
    setCrumb({ label, listTo, listLabel })
    return () => setCrumb(null)
  }, [label, listTo, listLabel, setCrumb])
}

export function DetailCrumbProvider({ value, children }: { value: Ctx; children: ReactNode }) {
  return <DetailCrumbContext.Provider value={value}>{children}</DetailCrumbContext.Provider>
}
