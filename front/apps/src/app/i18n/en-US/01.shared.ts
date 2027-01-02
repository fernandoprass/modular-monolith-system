import { LOOKUP_TYPE_ENUM } from './enums'

export const sharedMessages = {
  actions: {
    addNew: 'Add new',
    addTranslation: 'Add language',
    applyTranslation: 'Apply',
    editTranslation: 'Edit translation',
  },
  enums: {
    lookupType: LOOKUP_TYPE_ENUM,
  },
  labels: {
    lookup: 'Lookup',
    lookups: 'Lookups',
    metadata: 'Metadata',
    organization: 'Organization',
    originalCode: 'Original code',
    parent: 'Parent',
    system: 'System-wide',
    translations: 'Translations',
  },
  messages: {
    addPreview: 'Preview only. Adding a lookup will not save it or change your selection.',
    atLeastOne: 'Keep at least one translation.',
    cannotEdit: 'You cannot edit this lookup.',
    deleted: 'Lookup deleted.',
    deleteLookup: 'Delete {{code}} ({{value}}), all its child lookups and their translations? This cannot be undone.',
    discard: 'Discard unsaved changes?',
    draft: 'Translation changes are saved together when you save the lookup.',
    duplicateLanguage: 'This language already has a translation.',
    invalidParent: 'Select a different parent in the same organization scope.',
    loadFailed: 'The lookup could not be loaded.',
    noEditableTypes: 'No lookup types are available for you to create.',
    parentRequired: 'Select a parent lookup.',
    removeTranslation: 'Remove this translation? Save the lookup to apply the removal.',
    saved: 'Lookup saved.',
    systemOrganization: 'Leave organization empty for a system-wide lookup.',
    translationDraft: 'Apply adds this translation to your draft. Save the lookup to keep all changes.',
    unsupportedLanguage: 'Select a supported language.',
  },
} as const
