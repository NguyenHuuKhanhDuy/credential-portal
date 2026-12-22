import * as requests from '@/shared/api/generated/endpoints/credential-requests/credential-requests'
import * as shares from '@/shared/api/generated/endpoints/credential-shares/credential-shares'
import type { Kind } from './common'

/** The calls request links and share links have in common, picked by kind. */
export const linkApi = {
  requests: {
    address: requests.getApiCredentialsRequestsIdAddress,
    create: requests.postApiCredentialsRequests,
    extend: requests.postApiCredentialsRequestsIdExtend,
    revoke: requests.postApiCredentialsRequestsIdRevoke,
    unlock: requests.postApiCredentialsRequestsIdUnlock,
    passcode: requests.postApiCredentialsRequestsIdPasscode,
    reveal: requests.postApiCredentialsRequestsIdFieldsFieldIdReveal,
  },
  shares: {
    address: shares.getApiCredentialsSharesIdAddress,
    create: shares.postApiCredentialsShares,
    extend: shares.postApiCredentialsSharesIdExtend,
    revoke: shares.postApiCredentialsSharesIdRevoke,
    unlock: shares.postApiCredentialsSharesIdUnlock,
    passcode: shares.postApiCredentialsSharesIdPasscode,
    reveal: shares.postApiCredentialsSharesIdFieldsFieldIdReveal,
  },
} satisfies Record<Kind, unknown>

export const purgeRequest = requests.postApiCredentialsRequestsIdPurge
