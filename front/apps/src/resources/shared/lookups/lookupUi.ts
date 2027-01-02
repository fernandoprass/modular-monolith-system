import type { StoredUser } from '../../../auth/tokenStorage'
import type { PlainTranslationKey, Translate } from '../../../app/i18n/i18n'
import { LOOKUP_TYPE_ENUM, type LookupType, type LookupTypeDto } from './lookupTypes'

export const LOOKUP_TYPE_ENUM_KEYS: Record<LookupType, PlainTranslationKey> = {
  [LOOKUP_TYPE_ENUM.country]: 'features.shared.enums.lookupType.country',
  [LOOKUP_TYPE_ENUM.countrySubdivision]: 'features.shared.enums.lookupType.countrySubdivision',
}

export function canAddLookup(type: LookupTypeDto | undefined, user: StoredUser | null): boolean {
  return type?.allowTenantEdit === true && (user?.isSystemAdmin === true || user?.isOrganizationAdmin === true)
}

export function getLookupTypeEnum(value: string, t: Translate): string {
  switch (value) {
    case LOOKUP_TYPE_ENUM.country: return t(LOOKUP_TYPE_ENUM_KEYS.country)
    case LOOKUP_TYPE_ENUM.countrySubdivision: return t(LOOKUP_TYPE_ENUM_KEYS[LOOKUP_TYPE_ENUM.countrySubdivision])
    default: return value
  }
}
