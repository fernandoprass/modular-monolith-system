import { useEffect, useState } from 'react'
import { useAuth } from '../../../auth/AuthProvider'
import { getLookupItems } from './lookupApi'
import { LOOKUP_ITEMS_DEFAULTS, type LookupItemsRequest, type LookupItemsResponse } from './lookupTypes'

type LookupItemsState = {
  scope: string
  requestKey: string
  data: LookupItemsResponse | null
  error: unknown
}

/** Keeps type settings and parent context available to selectors and future item editors. */
export function useLookupItems({
  type, parentId, organizationId: requestedOrganizationId, search = '', languageCode, selectedId = '',
  includeInactive = false, take = LOOKUP_ITEMS_DEFAULTS.take,
}: LookupItemsRequest, enabled = true) {
  const { user } = useAuth()
  const userId = user?.id
  const organizationId = user?.organizationId
  const userLanguage = user?.language
  const normalizedType = type.trim().toLowerCase()
  const normalizedParentId = parentId?.trim() || undefined
  const scope = JSON.stringify([normalizedType, normalizedParentId, languageCode, userLanguage, userId, organizationId, requestedOrganizationId])
  const requestKey = JSON.stringify([scope, search, selectedId, includeInactive, take, enabled])
  const [state, setState] = useState<LookupItemsState | null>(null)
  const canLoad = enabled && normalizedType.length > 0

  useEffect(() => {
    if (!canLoad) return
    let active = true
    const timeoutId = window.setTimeout(async () => {
      try {
        const data = await getLookupItems({ type: normalizedType, parentId: normalizedParentId,
          search, languageCode, selectedId, includeInactive, take, organizationId: requestedOrganizationId })
        if (active) setState({ scope, requestKey, data, error: null })
      } catch (error) {
        if (active) setState({ scope, requestKey, data: null, error })
      }
    }, LOOKUP_ITEMS_DEFAULTS.debounceMs)
    return () => {
      active = false
      window.clearTimeout(timeoutId)
    }
  }, [canLoad, normalizedType, normalizedParentId, search, languageCode, selectedId, includeInactive, take, scope, requestKey, requestedOrganizationId])

  return {
    data: canLoad && state?.scope === scope ? state.data : null,
    error: canLoad && state?.requestKey === requestKey ? state.error : null,
    isLoading: canLoad && state?.requestKey !== requestKey,
  }
}
