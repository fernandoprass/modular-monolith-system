import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useTranslate } from '../../../app/i18n/i18n'
import { Button } from '../../../components/ui/button'
import { Checkbox } from '../../../components/ui/checkbox'
import { Dialog } from '../../../components/ui/dialog-confirm'
import { Field, FieldError, FieldGroup, FieldLabel } from '../../../components/ui/form'
import { Input } from '../../../components/ui/input'
import { Select } from '../../../components/ui/select'
import { Textarea } from '../../../components/ui/textarea'
import { LANGUAGE_OPTIONS } from '../../../shared/languages'
import { toTranslatedOptions } from '../../../shared/translatedOptions'
import { createValidationErrorMap } from '../../../shared/validation'
import { createLookupTranslationSchema, EMPTY_LOOKUP_TRANSLATION, type LookupTranslationForm } from './lookupForm'

type Props = {
  open: boolean
  translation: LookupTranslationForm | null
  usedLanguages: string[]
  onClose: () => void
  onApply: (value: LookupTranslationForm) => void
}

export function LookupTranslationDialog({ open, translation, usedLanguages, onClose, onApply }: Props) {
  const t = useTranslate()
  const options = LANGUAGE_OPTIONS.filter(option => option.value === translation?.languageCode || !usedLanguages.includes(option.value))
  const firstLanguage = options[0]?.value ?? ''
  const form = useForm<LookupTranslationForm>({ defaultValues: EMPTY_LOOKUP_TRANSLATION,
    resolver: zodResolver(createLookupTranslationSchema(t), { error: createValidationErrorMap(t) }) })
  const { reset } = form
  useEffect(() => {
    if (open) reset(translation ?? { ...EMPTY_LOOKUP_TRANSLATION, languageCode: firstLanguage })
  }, [open, translation, firstLanguage, reset])

  function apply(value: LookupTranslationForm) {
    if (value.languageCode !== translation?.languageCode && usedLanguages.includes(value.languageCode)) {
      form.setError('languageCode', { message: t('features.shared.messages.duplicateLanguage') })
      return
    }
    onApply(value)
  }

  return <Dialog open={open} onOpenChange={value => !value && onClose()}
    backLabel={t('common.actions.cancel')} title={t(translation ? 'features.shared.actions.editTranslation' : 'features.shared.actions.addTranslation')}>
    <form className="edit-form dialog-body lookup-translation-dialog-body" noValidate onSubmit={form.handleSubmit(apply)}>
      <p className="page-subtitle">{t('features.shared.messages.translationDraft')}</p>
      <FieldGroup>
        <Controller control={form.control} name="languageCode" render={({ field }) => <Field data-invalid={!!form.formState.errors.languageCode}>
          <FieldLabel htmlFor="lookup-translation-language">{t('common.labels.language')}</FieldLabel>
          <Select {...field} id="lookup-translation-language" onValueChange={field.onChange} disabled={translation !== null}
            options={toTranslatedOptions(options, t)} aria-invalid={!!form.formState.errors.languageCode}
            aria-describedby="lookup-translation-language-error" />
          <FieldError id="lookup-translation-language-error">{form.formState.errors.languageCode?.message}</FieldError>
        </Field>} />
        {(['code', 'value'] as const).map(name => <Field key={name} data-invalid={!!form.formState.errors[name]}>
          <FieldLabel htmlFor={`lookup-translation-${name}`}>{t(name === 'code' ? 'common.labels.code' : 'common.labels.value')}</FieldLabel>
          <Input id={`lookup-translation-${name}`} {...form.register(name)} aria-invalid={!!form.formState.errors[name]}
            aria-describedby={`lookup-translation-${name}-error`} />
          <FieldError id={`lookup-translation-${name}-error`}>{form.formState.errors[name]?.message}</FieldError>
        </Field>)}
        <Field data-invalid={!!form.formState.errors.description}>
          <FieldLabel htmlFor="lookup-translation-description">{t('common.labels.description')}</FieldLabel>
          <Textarea id="lookup-translation-description" {...form.register('description')} aria-invalid={!!form.formState.errors.description}
            aria-describedby="lookup-translation-description-error" />
          <FieldError id="lookup-translation-description-error">{form.formState.errors.description?.message}</FieldError>
        </Field>
        <Controller control={form.control} name="isActive" render={({ field }) =>
          <Checkbox checked={field.value} onCheckedChange={field.onChange} label={t('common.labels.isActive')} />} />
      </FieldGroup>
      <div className="form-actions">
        <Button type="button" variant="outline" onClick={onClose}>{t('common.actions.cancel')}</Button>
        <Button type="submit">{t('features.shared.actions.applyTranslation')}</Button>
      </div>
    </form>
  </Dialog>
}
