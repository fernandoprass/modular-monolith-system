import { z } from 'zod'
import type { Translate } from '../../../app/i18n/i18n'
import { LANGUAGE_CODES, LANGUAGE_OPTIONS, normalizeLanguageCode } from '../../../shared/languages'
import type { LookupCreateRequest, LookupDto, LookupUpdateRequest } from './lookupTypes'

export const EMPTY_LOOKUP_TRANSLATION = {
  languageCode: LANGUAGE_CODES.english as string, code: '', value: '', description: '', isActive: true,
}
export const EMPTY_LOOKUP_FORM = { parentId: '', isActive: true, translations: [EMPTY_LOOKUP_TRANSLATION] }

export function createLookupTranslationSchema(t: Translate) {
  return z.object({
    languageCode: z.string().transform(normalizeLanguageCode).refine(
      language => LANGUAGE_OPTIONS.some(option => option.value === language), t('features.shared.messages.unsupportedLanguage')),
    code: z.string().trim().min(1).max(100),
    value: z.string().trim().min(1).max(500),
    description: z.string().trim(),
    isActive: z.boolean(),
  })
}

export function createLookupFormSchema(t: Translate) {
  return z.object({
    parentId: z.union([z.literal(''), z.uuid()]),
    isActive: z.boolean(),
    translations: z.array(createLookupTranslationSchema(t)).min(1, t('features.shared.messages.atLeastOne'))
      .refine(items => new Set(items.map(item => item.languageCode)).size === items.length,
        t('features.shared.messages.duplicateLanguage')),
  })
}

export type LookupTranslationForm = z.infer<ReturnType<typeof createLookupTranslationSchema>>
export type LookupForm = z.infer<ReturnType<typeof createLookupFormSchema>>

export function createLookupEditorSchema(t: Translate, parentRequiredTypes: string[] = []) {
  return createLookupFormSchema(t).extend({ type: z.string().min(1), organizationId: z.union([z.literal(''), z.uuid()]) })
    .refine(value => !parentRequiredTypes.includes(value.type) || !!value.parentId,
      { path: ['parentId'], message: t('features.shared.messages.parentRequired') })
}
export type LookupEditorForm = z.infer<ReturnType<typeof createLookupEditorSchema>>

export function toLookupCreateRequest(form: LookupEditorForm): LookupCreateRequest {
  return { type: form.type, organizationId: form.organizationId || null, parentId: form.parentId || null,
    isActive: form.isActive, metadata: null,
    translations: form.translations.map(item => ({ ...item, description: item.description || null })) }
}

export function toLookupForm(lookup: LookupDto): LookupForm {
  return { parentId: lookup.parentId ?? '', isActive: lookup.isActive,
    translations: lookup.translations.map(item => ({
      languageCode: normalizeLanguageCode(item.languageCode), code: item.code, value: item.value,
      description: item.description ?? '', isActive: item.isActive,
    })) }
}

export function toLookupUpdateRequest(form: LookupForm, lookup: LookupDto): LookupUpdateRequest {
  return { parentId: form.parentId || null, isActive: form.isActive, revision: lookup.revision,
    translations: form.translations.map(item => ({ ...item, description: item.description || null })) }
}
