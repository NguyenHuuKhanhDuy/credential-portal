import { useGetApiCredentialsOptions } from '@/shared/api/generated/endpoints/credential-setup/credential-setup'

export const DEFAULT_TIME_ZONE = 'Asia/Ho_Chi_Minh'

/** Defaults, limits and the company's time zone, shared by every screen of the module. */
export function useCredentialOptions() {
  const query = useGetApiCredentialsOptions()
  const data = query.data?.data.data
  return {
    query,
    settings: data?.settings,
    stamp: data?.stamp,
    companyName: data?.companyName ?? '',
    timeZone: data?.timeZone || DEFAULT_TIME_ZONE,
  }
}
