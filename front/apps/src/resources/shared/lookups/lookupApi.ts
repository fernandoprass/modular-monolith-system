import { z } from 'zod'
import { API_PATHS } from '../../../data/apiPaths'
import { deleteJson, getJson, getJsonWithQuery, postJson, putJson } from '../../../data/httpClient'
import { getApiSuccessText, unwrapResult } from '../../../data/result'
import type { LookupCreateRequest, LookupDto, LookupUpdateRequest, LookupTypeDto } from './lookupTypes'
import { normalizeLanguageCode, type LanguageCode } from '../../../shared/languages'
import type { PagedResultDto } from '../../../shared/pagination'
import { LOOKUP_TYPE_ENUM, LOOKUP_FILTER_VALUES, type LookupListQuery, type LookupLiteDto } from './lookupTypes'
import { LOOKUP_ITEMS_DEFAULTS, LOOKUP_ITEMS_QUERY_PARAMS, type LookupItemsRequest, type LookupItemsResponse } from './lookupTypes'

const lookupTypeSchema = z.object({
    type: z.string(), parentType: z.string().nullable(), allowTenantEdit: z.boolean(),
    codeFormat: z.number(), codeMaxLength: z.number(), codePaddingWidth: z.number().nullable(),
    padCodeWithZeros: z.boolean(), codeGenerationMode: z.number(), metadataSchema: z.unknown().optional().transform(value => value ?? null),
    sortedBy: z.number(), showCode: z.boolean(),
})

const lookupItemsSchema = z.object({
  type: lookupTypeSchema,
  languageCode: z.string(),
  parent: z.object({ id: z.string(), code: z.string(), value: z.string(), type: z.string() }).nullable(),
  items: z.array(z.object({ id: z.string(), code: z.string(), value: z.string(), isActive: z.boolean() })),
})

export async function getLookupTypes(): Promise<LookupTypeDto[]> {
  return z.array(lookupTypeSchema).parse(unwrapResult<unknown>(await getJson(API_PATHS.shared.lookups.types)))
}

export async function getLookupItems(request: LookupItemsRequest): Promise<LookupItemsResponse> {
  const keys = LOOKUP_ITEMS_QUERY_PARAMS
  const query = new URLSearchParams({
    [keys.type]: request.type.trim().toLowerCase(),
    [keys.includeInactive]: String(request.includeInactive ?? false),
    [keys.take]: String(request.take ?? LOOKUP_ITEMS_DEFAULTS.take),
  })
  for (const key of [keys.parentId, keys.search, keys.languageCode, keys.selectedId] as const) {
    const value = request[key]?.trim()
    if (value) query.set(key, value)
  }
  if (request.organizationId) query.set('organizationId', request.organizationId)
  const response = await getJsonWithQuery(API_PATHS.shared.lookups.items, query)
  return lookupItemsSchema.parse(unwrapResult<unknown>(response))
}

const lookupPageSchema = z.object({
  items: z.array(z.object({
    id: z.string(), type: z.string(), code: z.string(), value: z.string(),
    languageCode: z.string().nullable(), revision: z.number().int().nonnegative(),
    isActive: z.boolean(), parentId: z.string().nullable(), organizationId: z.string().nullable(),
  })),
  pageNumber: z.number(), pageSize: z.number(), totalCount: z.number(), totalPages: z.number(),
})

const lookupDetailSchema = z.object({
  id: z.string(), type: z.string(), code: z.string(), isActive: z.boolean(), revision: z.number().int().nonnegative(),
  parentId: z.string().nullable(), organizationId: z.string().nullable(), metadata: z.unknown().optional().transform(value => value ?? null),
  translations: z.array(z.object({
    id: z.string(), lookupId: z.string(), languageCode: z.string().transform(normalizeLanguageCode),
    code: z.string(), value: z.string(), description: z.string().nullable(), isActive: z.boolean(),
  })).min(1),
})

export async function getLookup(id: string): Promise<LookupDto> {
  return lookupDetailSchema.parse(unwrapResult<unknown>(await getJson(API_PATHS.shared.lookups.byId(id))))
}

export async function deleteLookup(id: string): Promise<string> {
  return getApiSuccessText(await deleteJson(API_PATHS.shared.lookups.byId(id)))
}

export async function updateLookup(id: string, request: LookupUpdateRequest): Promise<string> {
  return getApiSuccessText(await putJson(API_PATHS.shared.lookups.byId(id), request))
}

export async function createLookup(request: LookupCreateRequest) {
  const response = await postJson(API_PATHS.shared.lookups.list, request)
  return { data: lookupDetailSchema.parse(unwrapResult<unknown>(response)), message: getApiSuccessText(response) }
}

const COUNTRY_PAGE_SIZE = 200

export async function getCountryNames(languageCode: LanguageCode): Promise<Map<string, string>> {
  const names = new Map<string, string>()
  let pageNumber = 1
  while (true) {
    const page = await getLookups({
      type: LOOKUP_TYPE_ENUM.country, languageCode, pageNumber, pageSize: COUNTRY_PAGE_SIZE,
      code: '', value: '', parentId: '', organizationId: '', isActive: 'all',
    })
    for (const country of page.items) names.set(country.id, country.value)
    if (pageNumber >= page.totalPages) return names
    pageNumber++
  }
}

export async function getLookups(request: LookupListQuery): Promise<PagedResultDto<LookupLiteDto>> {
  const query = new URLSearchParams({
    LanguageCode: request.languageCode,
    PageNumber: String(request.pageNumber),
    PageSize: String(request.pageSize),
  })
  query.set('IsActive', request.isActive === 'all' ? '' : request.isActive ?? 'true')
  if (request.organizationId) query.set('OrganizationId', request.organizationId)
  if (request.parentId) query.set('ParentId', request.parentId)
  if (request.type !== LOOKUP_FILTER_VALUES.all) query.set('Type', request.type)
  if (request.code.trim()) query.set('Code', request.code.trim())
  if (request.value.trim()) query.set('Value', request.value.trim())
  const response = await getJsonWithQuery(API_PATHS.shared.lookups.list, query)
  return lookupPageSchema.parse(unwrapResult<unknown>(response))
}
