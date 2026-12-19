import { LOOKUP_TYPE_ENUM } from './enums'

export const sharedMessages = {
  enums: {
    lookupType: LOOKUP_TYPE_ENUM,
  },
  labels: {
    lookups: 'Lookups',
    lookup: 'lookup',
    translations: 'Translations',
    parent: 'Parent',
    organization: 'Organization',
    system: 'System-wide',
    originalCode: 'Original code',
  },
  actions: {
    addTranslation: 'Add language',
    editTranslation: 'Edit translation',
    applyTranslation: 'Apply',
  },
  messages: {
    noEditableTypes: 'No lookup types are available for you to create.',
    parentRequired: 'Select a parent lookup.',
    systemOrganization: 'Leave organization empty for a system-wide lookup.',
    translationDraft: 'Apply adds this translation to your draft. Save the lookup to keep all changes.',
    draft: 'Translation changes are saved together when you save the lookup.',
    saved: 'Lookup saved.',
    discard: 'Discard unsaved changes?',
    removeTranslation: 'Remove this translation? Save the lookup to apply the removal.',
    atLeastOne: 'Keep at least one translation.',
    duplicateLanguage: 'This language already has a translation.',
    unsupportedLanguage: 'Select a supported language.',
    cannotEdit: 'You cannot edit this lookup.',
    invalidParent: 'Select a different parent in the same organization scope.',
    loadFailed: 'The lookup could not be loaded.',
  },
} as const
