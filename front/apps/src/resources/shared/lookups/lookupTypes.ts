import type { LanguageCode } from '../../../shared/languages'

export const LOOKUP_ITEMS_DEFAULTS = { debounceMs: 350, take: 25 } as const
export const LOOKUP_ITEMS_QUERY_PARAMS = {
  type: 'type', parentId: 'parentId', search: 'search', languageCode: 'languageCode',
  selectedId: 'selectedId', includeInactive: 'includeInactive', take: 'take',
} as const

export type LookupItemsRequest = {
  type: string
  parentId?: string | null
  search?: string
  languageCode?: LanguageCode
  selectedId?: string
  includeInactive?: boolean
  take?: number
  organizationId?: string
}

export type LookupTypeDto = {
  type: string
  parentType: string | null
  allowTenantEdit: boolean
  codeFormat: number
  codeMaxLength: number
  codePaddingWidth: number | null
  padCodeWithZeros: boolean
  codeGenerationMode: number
  metadataSchema: unknown
  sortedBy: number
  showCode: boolean
}

export type LookupItemDto = { id: string; code: string; value: string; isActive: boolean }
export type LookupParentDto = { id: string; code: string; value: string; type: string }
export type LookupItemsResponse = {
  type: LookupTypeDto
  languageCode: string
  parent: LookupParentDto | null
  items: LookupItemDto[]
}

export const LOOKUP_TYPE_ENUM = {
  country: 'country',
  countrySubdivision: 'country-subdivision',
} as const

export type LookupType = typeof LOOKUP_TYPE_ENUM[keyof typeof LOOKUP_TYPE_ENUM]
export const LOOKUP_FILTER_VALUES = { all: 'all' } as const

export type LookupSearchForm = {
  code: string
  languageCode: LanguageCode
  type: string
  isActive: 'all' | 'true' | 'false'
  organizationId: string
  value: string
}

export type LookupListQuery = LookupSearchForm & {
  parentId?: string | null
  pageNumber: number
  pageSize: number
}

export type LookupLiteDto = {
  id: string
  type: string
  code: string
  value: string
  languageCode: string | null
  isActive: boolean
  parentId: string | null
  organizationId: string | null
  revision: number
}

export type LookupTranslationRequest = {
  languageCode: string
  code: string
  value: string
  description: string | null
  isActive: boolean
}

export type LookupTranslationDto = LookupTranslationRequest & { id: string; lookupId: string }
export type LookupDto = Omit<LookupLiteDto, 'value' | 'languageCode'> & {
  translations: LookupTranslationDto[]
  metadata: unknown
}
export type LookupUpdateRequest = {
  parentId: string | null
  isActive: boolean
  translations: LookupTranslationRequest[]
  revision: number
  metadata?: unknown
  updateMetadata?: boolean
}
export type LookupCreateRequest = Omit<LookupUpdateRequest, 'revision' | 'updateMetadata'> & { type: string; organizationId: string | null }
