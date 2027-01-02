import assert from 'node:assert/strict'
import { after, beforeEach, test } from 'node:test'
import { createServer } from 'vite'
import { createElement } from 'react'
import { renderToStaticMarkup } from 'react-dom/server'
import { MemoryRouter } from 'react-router-dom'

const server = await createServer({ server: { middlewareMode: true, watch: null, hmr: false, ws: false }, appType: 'custom', optimizeDeps: { noDiscovery: true, include: [] } })
const originalStorage = Object.getOwnPropertyDescriptor(globalThis, 'localStorage')
const originalFetch = globalThis.fetch
after(async () => {
  await server.close()
  if (originalStorage) Object.defineProperty(globalThis, 'localStorage', originalStorage)
  else delete globalThis.localStorage
  globalThis.fetch = originalFetch
})
const { tokenStorage } = await server.ssrLoadModule('/src/auth/tokenStorage.ts')
const { canAddLookup } = await server.ssrLoadModule('/src/resources/shared/lookups/lookupUi.ts')
const { getOrganizations } = await server.ssrLoadModule('/src/resources/iam/organizations/organizationApi.ts')
const { createOrganizationTableColumns } = await server.ssrLoadModule('/src/resources/iam/organizations/OrganizationListPageColumns.tsx')
const { getCountryNames, deleteLookup, getLookups, getLookupItems, getLookup, updateLookup, createLookup, getLookupTypes } = await server.ssrLoadModule('/src/resources/shared/lookups/lookupApi.ts')
const { toLookupForm, toLookupUpdateRequest, createLookupFormSchema, createLookupEditorSchema, toLookupCreateRequest } = await server.ssrLoadModule('/src/resources/shared/lookups/lookupForm.ts')
const { createTranslate } = await server.ssrLoadModule('/src/app/i18n/i18n.ts')
const { createLookupTableColumns } = await server.ssrLoadModule('/src/resources/shared/lookups/LookupListPageColumns.tsx')
const { LookupListPage } = await server.ssrLoadModule('/src/resources/shared/lookups/LookupListPage.tsx')
const { AuthProvider } = await server.ssrLoadModule('/src/auth/AuthProvider.tsx')
const { ToastProvider } = await server.ssrLoadModule('/src/app/ToastProvider.tsx')

beforeEach(() => {
  const items = new Map()
  Object.defineProperty(globalThis, 'localStorage', { configurable: true, value: {
    getItem: key => items.get(key) ?? null,
    setItem: (key, value) => items.set(key, value),
    removeItem: key => items.delete(key),
  } })
})

test('lookup API sends server filters and pagination and unwraps empty pages', async () => {
  const page = { items: [], pageNumber: 2, pageSize: 10, totalCount: 0, totalPages: 0 }
  let requested
  globalThis.fetch = async url => {
    requested = new URL(url)
    return new Response(JSON.stringify({ data: page, isSuccess: true, messages: [] }), { status: 200 })
  }
  const result = await getLookups({ code: ' BR ', value: ' Brasil ', type: 'state', languageCode: 'pt-BR', pageNumber: 2, pageSize: 10 })
  assert.equal(requested.pathname, '/api/v1/shared/lookups')
  assert.deepEqual(Object.fromEntries(requested.searchParams), { LanguageCode: 'pt-BR', PageNumber: '2', PageSize: '10', IsActive: 'true', Type: 'state', Code: 'BR', Value: 'Brasil' })
  assert.deepEqual(result, page)
  await getLookups({ code: ' ', value: '', type: 'all', languageCode: 'en-US', pageNumber: 1, pageSize: 25 })
  assert.equal(requested.searchParams.has('Type'), false)
  assert.equal(requested.searchParams.has('Code'), false)
  assert.equal(requested.searchParams.has('Value'), false)
})

const lookupItemsResponse = {
  type: {
    type: 'country-subdivision', parentType: 'country', allowTenantEdit: true,
    codeFormat: 1, codeMaxLength: 2, codePaddingWidth: null, padCodeWithZeros: false,
    codeGenerationMode: 1, metadataSchema: null, sortedBy: 2, showCode: true,
  },
  languageCode: 'pt-BR',
  parent: { id: 'brazil', code: 'BRA', value: 'Brasil', type: 'country' },
  items: [{ id: 'rs', code: 'RS', value: 'Rio Grande do Sul', isActive: true }],
}

test('Add new requires an editable lookup type and either administrator role', () => {
  const editable = lookupItemsResponse.type
  const protectedType = { ...editable, allowTenantEdit: false }
  for (const user of [{ isSystemAdmin: true }, { isOrganizationAdmin: true }]) {
    assert.equal(canAddLookup(editable, user), true)
    assert.equal(canAddLookup(protectedType, user), false)
    assert.equal(canAddLookup(undefined, user), false)
  }
  assert.equal(canAddLookup(editable, { isSystemAdmin: false, isOrganizationAdmin: false }), false)
  assert.equal(canAddLookup(editable, null), false)
})

test('lookup items sends selection and parent filters and preserves settings and parent context', async () => {
  let requested
  globalThis.fetch = async url => {
    requested = new URL(url)
    return new Response(JSON.stringify({ data: lookupItemsResponse, isSuccess: true, messages: [] }))
  }
  const result = await getLookupItems({ type: ' Country-Subdivision ', parentId: ' brazil ',
    search: ' Rio ', languageCode: 'pt-BR', selectedId: 'rs', take: 50, includeInactive: true })
  assert.equal(requested.pathname, '/api/v1/shared/lookups/items')
  assert.deepEqual(Object.fromEntries(requested.searchParams), {
    type: 'country-subdivision', parentId: 'brazil', search: 'Rio', languageCode: 'pt-BR',
    selectedId: 'rs', take: '50', includeInactive: 'true',
  })
  assert.deepEqual(result, lookupItemsResponse)
  await getLookupItems({ type: 'country', parentId: null, selectedId: '', search: ' ' })
  assert.deepEqual(Object.fromEntries(requested.searchParams), { type: 'country', take: '30', includeInactive: 'false' })
})

test('lookup items rejects malformed payloads instead of displaying incorrect options', async () => {
  globalThis.fetch = async () => new Response(JSON.stringify({ data: {
    ...lookupItemsResponse, items: [{ id: 'rs', code: 1, value: 'State', isActive: true }],
  }, isSuccess: true, messages: [] }))
  await assert.rejects(() => getLookupItems({ type: 'country-subdivision' }))
})

function renderSearch(isSystemAdmin, permissions) {
  tokenStorage.setToken('test-token')
  tokenStorage.setUser({ id: 'test-user', fullName: 'Test', language: 'pt-BR', isSystemAdmin })
  tokenStorage.setPermissions(permissions)
  return renderToStaticMarkup(createElement(AuthProvider, null,
    createElement(ToastProvider, null, createElement(MemoryRouter, null, createElement(LookupListPage)))))
}

test('lookup Create is visible only to administrators and users with write permission', () => {
  assert.match(renderSearch(true, []), />Create</)
  assert.match(renderSearch(false, ['shared.lookups.read', 'shared.lookups.write']), />Create</)
  assert.doesNotMatch(renderSearch(false, ['shared.lookups.read', 'shared.lookups.update']), />Create</)
})

test('lookup actions always show View and restrict Edit and Delete to writable rows', () => {
  const columns = createLookupTableColumns(createTranslate('en-US'), {
    canWrite: row => row.writable,
    onView() {}, onEdit() {}, onDelete() {},
  })
  const actions = columns.find(column => column.id === 'actions')
  const render = writable => renderToStaticMarkup(actions.cell({ row: { original: { writable } } }))
  const protectedRow = render(false)
  assert.match(protectedRow, /title="View"/)
  assert.doesNotMatch(protectedRow, /title="Edit"|title="Delete"/)
  const editableRow = render(true)
  for (const label of ['View', 'Edit', 'Delete']) assert.ok(editableRow.includes(`title="${label}"`))
})

test('lookup deletion uses the item endpoint and preserves the API message', async () => {
  globalThis.fetch = async (url, options) => {
    assert.equal(new URL(url).pathname, '/api/v1/shared/lookups/lookup-id')
    assert.equal(options.method, 'DELETE')
    return new Response(JSON.stringify({ isSuccess: true, messages: [], title: 'Deleted' }))
  }
  assert.equal(await deleteLookup('lookup-id'), 'Deleted')
})

test('lookup creation posts all translations, preserves code case and returns the created record', async () => {
  const schema = createLookupEditorSchema(createTranslate('en-US'), ['country-subdivision'])
  const draft = { type: 'country', organizationId: '', parentId: '', isActive: true,
    translations: [
      { languageCode: 'en-US', code: ' BRA ', value: 'Brazil', description: '', isActive: true },
      { languageCode: 'pt-BR', code: 'BRA', value: 'Brasil', description: '', isActive: true },
    ] }
  assert.equal(schema.safeParse({ ...draft, translations: [] }).success, false)
  assert.equal(schema.safeParse({ ...draft, type: 'country-subdivision' }).success, false)
  const request = toLookupCreateRequest(schema.parse(draft))
  assert.equal(request.organizationId, null)
  assert.equal(request.translations[0].code, 'BRA')
  globalThis.fetch = async (url, options) => {
    assert.equal(new URL(url).pathname, '/api/v1/shared/lookups')
    assert.equal(options.method, 'POST')
    assert.deepEqual(JSON.parse(options.body), request)
    return new Response(JSON.stringify({ isSuccess: true, title: 'Created', messages: [], data: {
      ...request, id: 'brazil', code: 'BRA', revision: 1,
      translations: request.translations.map((item, index) => ({ ...item, id: String(index), lookupId: 'brazil' })),
    } }), { status: 201 })
  }
  const result = await createLookup(request)
  assert.equal(result.data.id, 'brazil')
  assert.equal(result.data.translations.length, 2)
  assert.equal(result.message, 'Created')
})

test('only sysadmins see Type; lookup search has no Language filter or column', () => {
  const admin = renderSearch(true, [])
  assert.match(admin, /id="lookup-type"/)
  const reader = renderSearch(false, ['shared.lookups.read'])
  assert.doesNotMatch(reader, /id="lookup-type"/)
  assert.doesNotMatch(reader, /id="lookup-language"|>Language</)
  assert.doesNotMatch(admin, /id="lookup-language"|>Language</)
  assert.match(reader, /id="lookup-code"/)
  assert.match(reader, /id="lookup-value"/)
  assert.doesNotMatch(renderSearch(false, []), /id="lookup-code"/)
})

test('lookup edit keeps all languages and metadata while omitting immutable fields from PUT', async () => {
  const detail = {
    id: 'brazil', type: 'country', code: 'BRA', revision: 2, parentId: null, organizationId: null, isActive: true,
    metadata: { subdivisionLabels: { 'pt-BR': { singular: 'Estado', plural: 'Estados' } } },
    translations: [
      { id: 'english', lookupId: 'brazil', languageCode: 'en-US', code: 'BRA', value: 'Brazil', description: null, isActive: true },
      { id: 'portuguese', lookupId: 'brazil', languageCode: 'pt-br', code: 'BRA', value: 'Brasil', description: 'Existing', isActive: false },
    ],
  }
  let submitted
  globalThis.fetch = async (url, options) => {
    assert.equal(new URL(url).pathname, '/api/v1/shared/lookups/brazil')
    if (options.method === 'PUT') {
      submitted = JSON.parse(options.body)
      return new Response(JSON.stringify({ isSuccess: true, messages: [], title: 'Saved' }))
    }
    return new Response(JSON.stringify({ data: detail, isSuccess: true, messages: [] }))
  }
  const loaded = await getLookup('brazil')
  const form = toLookupForm(loaded)
  form.translations[0].value = 'Brazil updated'
  form.translations.push({ languageCode: 'es-ES', code: 'BRA', value: 'Brasil', description: '', isActive: true })
  assert.equal(await updateLookup(loaded.id, toLookupUpdateRequest(form, loaded)), 'Saved')
  assert.deepEqual(Object.keys(submitted).sort(), ['isActive', 'parentId', 'revision', 'translations'])
  assert.equal(submitted.metadata, undefined)
  assert.equal(submitted.revision, 2)
  assert.equal(submitted.translations.length, 3)
  assert.deepEqual(submitted.translations[1], { languageCode: 'pt-BR', code: 'BRA', value: 'Brasil', description: 'Existing', isActive: false })
  assert.equal(submitted.translations[2].description, null)
  assert.equal(loaded.translations[0].value, 'Brazil')
})

test('lookup form rejects missing, duplicate and unsupported translations while preserving numeric codes', () => {
  const schema = createLookupFormSchema(createTranslate('en-US'))
  const translation = { languageCode: 'en-US', code: '001', value: 'One', description: '', isActive: true }
  const form = { parentId: '', isActive: true, translations: [translation] }
  assert.equal(schema.parse(form).translations[0].code, '001')
  assert.equal(schema.safeParse({ ...form, translations: [] }).success, false)
  assert.equal(schema.safeParse({ ...form, translations: [translation, { ...translation, languageCode: 'EN-us' }] }).success, false)
  assert.equal(schema.safeParse({ ...form, translations: [{ ...translation, languageCode: 'fr-FR' }] }).success, false)
  assert.equal(schema.safeParse({ ...form, translations: [{ ...translation, value: ' ' }] }).success, false)
})

test('lookup edit accepts omitted optional metadata without relaxing required translation fields', async () => {
  const detail = {
    id: 'country', type: 'country', code: 'ALA', revision: 1, isActive: true, parentId: null, organizationId: null,
    translations: [{ id: 'translation', lookupId: 'country', languageCode: 'en-US', code: 'ALA', value: 'Åland Islands', description: null, isActive: true }],
  }
  globalThis.fetch = async () => new Response(JSON.stringify({ data: detail, isSuccess: true, messages: [] }))
  assert.equal((await getLookup('country')).metadata, null)
  const { metadataSchema: omitted, ...type } = lookupItemsResponse.type
  assert.equal(omitted, null)
  globalThis.fetch = async () => new Response(JSON.stringify({ data: { ...lookupItemsResponse, type }, isSuccess: true, messages: [] }))
  assert.equal((await getLookupItems({ type: 'country' })).type.metadataSchema, null)
  const invalidDetail = { ...detail, translations: [{ ...detail.translations[0], code: null }] }
  globalThis.fetch = async () => new Response(JSON.stringify({ data: invalidDetail, isSuccess: true, messages: [] }))
  await assert.rejects(() => getLookup('country'))
})


test('type catalog includes newly seeded types without a frontend enum change', async () => {
  const type = { ...lookupItemsResponse.type, type: 'project-kind', parentType: null, allowTenantEdit: true }
  globalThis.fetch = async url => {
    assert.equal(new URL(url).pathname, '/api/v1/shared/lookups/types')
    return new Response(JSON.stringify({ data: [type], isSuccess: true, messages: [] }))
  }
  assert.deepEqual(await getLookupTypes(), [type])
})

test('management queries send inactive/all status and explicit organization scope', async () => {
  let requested
  globalThis.fetch = async url => {
    requested = new URL(url)
    return new Response(JSON.stringify({ data: { items: [], pageNumber: 1, pageSize: 25, totalCount: 0, totalPages: 0 }, isSuccess: true, messages: [] }))
  }
  const request = { code: '', value: '', type: 'all', languageCode: 'en-US', pageNumber: 1, pageSize: 25, organizationId: 'tenant', isActive: 'all' }
  await getLookups(request)
  assert.equal(requested.searchParams.get('IsActive'), '')
  assert.equal(requested.searchParams.get('OrganizationId'), 'tenant')
  await getLookups({ ...request, isActive: 'false' })
  assert.equal(requested.searchParams.get('IsActive'), 'false')
})

test('lookup list accepts the current lite contract and sends the parent filter', async () => {
  const item = { id: 'rs', type: 'country-subdivision', code: 'RS', value: 'Rio Grande do Sul',
    languageCode: 'en-US', isActive: false, parentId: 'brazil', organizationId: null, revision: 3 }
  globalThis.fetch = async url => {
    const query = new URL(url).searchParams
    assert.equal(query.get('ParentId'), 'brazil')
    assert.equal(query.has('RootsOnly'), false)
    return new Response(JSON.stringify({ data: {
      items: [item], pageNumber: 1, pageSize: 25, totalCount: 1, totalPages: 1,
    }, isSuccess: true, messages: [] }))
  }
  const result = await getLookups({ code: '', value: '', type: 'all', languageCode: 'en-US',
    pageNumber: 1, pageSize: 25, isActive: 'all', organizationId: '', parentId: 'brazil' })
  assert.deepEqual(result.items, [item])
})

test('organization search sends the selected country and omits it after reset', async () => {
  const requests = []
  globalThis.fetch = async url => {
    requests.push(new URL(url).searchParams)
    return Response.json({ isSuccess: true, messages: [], data: {
      items: [], pageNumber: 1, pageSize: 25, totalCount: 0, totalPages: 0,
    } })
  }
  const filters = { code: '', name: '', isActive: null, pageNumber: 1, pageSize: 25 }
  await getOrganizations({ ...filters, countryLkpId: 'country-id' })
  await getOrganizations({ ...filters, countryLkpId: null })
  assert.equal(requests[0].get('CountryLkpId'), 'country-id')
  assert.equal(requests[1].has('CountryLkpId'), false)
  assert.ok(requests.every(query => !query.has('Type')))
})

test('organization country column uses localized names from every lookup page', async () => {
  const pages = []
  globalThis.fetch = async url => {
    const params = new URL(url).searchParams
    assert.equal(params.get('Type'), 'country')
    assert.equal(params.get('LanguageCode'), 'pt-BR')
    const pageNumber = Number(params.get('PageNumber'))
    pages.push(pageNumber)
    const item = { type: 'country', languageCode: 'pt-BR', isActive: true, parentId: null, organizationId: null, revision: 1,
      ...(pageNumber === 1 ? { id: 'br', code: 'BRA', value: 'Brasil' } : { id: 'us', code: 'USA', value: 'Estados Unidos' }) }
    return Response.json({ isSuccess: true, messages: [], data: {
      items: [item], pageNumber, pageSize: 1, totalCount: 2, totalPages: 2,
    } })
  }
  const countryNames = await getCountryNames('pt-BR')
  const columns = createOrganizationTableColumns({ countryNames, countryLabel: 'Country', t: createTranslate('en-US') })
  assert.equal(columns.some(column => column.accessorKey === 'type'), false)
  const column = columns.find(column => column.accessorKey === 'countryLkpId')
  assert.equal(column.cell({ row: { original: { countryLkpId: 'us' } } }), 'Estados Unidos')
  assert.equal(column.cell({ row: { original: { countryLkpId: 'br' } } }), 'Brasil')
  assert.deepEqual(pages, [1, 2])
})
