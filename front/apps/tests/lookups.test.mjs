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
const { getLookups, getLookupItems, getLookup, updateLookup, createLookup } = await server.ssrLoadModule('/src/resources/shared/lookups/lookupApi.ts')
const { toLookupForm, toLookupUpdateRequest, createLookupFormSchema, createLookupEditorSchema, toLookupCreateRequest } = await server.ssrLoadModule('/src/resources/shared/lookups/lookupForm.ts')
const { createTranslate } = await server.ssrLoadModule('/src/app/i18n/i18n.ts')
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
  assert.deepEqual(Object.fromEntries(requested.searchParams), { LanguageCode: 'pt-BR', PageNumber: '2', PageSize: '10', Type: 'state', Code: 'BR', Value: 'Brasil' })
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
  assert.deepEqual(Object.fromEntries(requested.searchParams), { type: 'country', take: '25', includeInactive: 'false' })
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

test('lookup Create is visible only to administrators and users with create permission', () => {
  assert.match(renderSearch(true, []), />Create</)
  assert.match(renderSearch(false, ['shared.lookups.read', 'shared.lookups.create']), />Create</)
  assert.doesNotMatch(renderSearch(false, ['shared.lookups.read', 'shared.lookups.update']), />Create</)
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
      ...request, id: 'brazil', code: 'BRA',
      translations: request.translations.map((item, index) => ({ ...item, id: String(index), lookupId: 'brazil' })),
    } }), { status: 201 })
  }
  const result = await createLookup(request)
  assert.equal(result.data.id, 'brazil')
  assert.equal(result.data.translations.length, 2)
  assert.equal(result.message, 'Created')
})

test('only sysadmins see Type; readers retain language, Code and Value filters', () => {
  const admin = renderSearch(true, [])
  assert.match(admin, /id="lookup-type"/)
  const reader = renderSearch(false, ['shared.lookups.read'])
  assert.doesNotMatch(reader, /id="lookup-type"/)
  assert.match(reader, /id="lookup-language"/)
  assert.match(reader, /Portuguese/)
  assert.match(reader, /id="lookup-code"/)
  assert.match(reader, /id="lookup-value"/)
  assert.doesNotMatch(renderSearch(false, []), /id="lookup-code"/)
})

test('lookup edit keeps all languages and metadata while omitting immutable fields from PUT', async () => {
  const detail = {
    id: 'brazil', type: 'country', code: 'BRA', parentId: null, organizationId: null, isActive: true,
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
  assert.deepEqual(Object.keys(submitted).sort(), ['isActive', 'metadata', 'parentId', 'translations'])
  assert.deepEqual(submitted.metadata, detail.metadata)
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
    id: 'country', type: 'country', code: 'ALA', isActive: true, parentId: null, organizationId: null,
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
