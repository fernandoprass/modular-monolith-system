import { toTranslatedOptions } from '../../../shared/translatedOptions'
import { zodResolver } from '@hookform/resolvers/zod'
import { createValidationErrorMap } from '../../../shared/validation'
import { ArrowLeft, Edit } from 'lucide-react'
import { useCallback, useEffect, useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { useNavigate, useParams } from 'react-router-dom'
import { z } from 'zod'

import { useToast } from '../../../app/ToastProvider'
import { useTranslate } from '../../../app/i18n/i18n'
import { APP_ROUTES } from '../../../app/routes'
import { useAuth, useNotifyError } from '../../../auth/AuthProvider'
import { Button } from '../../../components/ui/button'
import { Card, CardContent } from '../../../components/ui/card'
import { Checkbox } from '../../../components/ui/checkbox'
import { Field, FieldDescription, FieldError, FieldGroup, FieldLabel } from '../../../components/ui/form'
import { Input } from '../../../components/ui/input'
import { Select } from '../../../components/ui/select'
import { Textarea } from '../../../components/ui/textarea'
import { LANGUAGE_OPTIONS } from '../../../shared/languages'
import { hasPermissionCode } from '../../../shared/permissions'
import { SHARED_PERMISSIONS } from '../../../shared/sharedConstants'
import { LookupSelect } from '../../shared/lookups/LookupSelect'
import { getLookupItems } from '../../shared/lookups/lookupApi'
import { LOOKUP_TYPE_ENUM } from '../../shared/lookups/lookupTypes'
import { getLookupTypeEnum } from '../../shared/lookups/lookupUi'
import { OrganizationCodeEditDialog } from './OrganizationCodeEditDialog'
import { getOrganization, updateOrganization } from './organizationApi'
import { ORGANIZATION_REQUEST_FIELDS, type OrganizationDto } from './organizationTypes'

const TEST_COUNTRY_CODE = 'USA'

type OrganizationEditForm = {
  countryLkpId: string
  countrySubdivisionLkpId: string
  defaultLanguage: string
  description: string
  isActive: boolean
  name: string
}

const organizationEditSchema = z.object({
  countryLkpId: z.string(),
  countrySubdivisionLkpId: z.string(),
  defaultLanguage: z.string().trim().min(1),
  description: z.string().trim().min(1),
  isActive: z.boolean(),
  name: z.string().trim().min(1),
})

function toForm(organization: OrganizationDto): OrganizationEditForm {
  return {
    countryLkpId: '',
    countrySubdivisionLkpId: '',
    defaultLanguage: organization.defaultLanguage,
    description: organization.description ?? '',
    isActive: organization.isActive,
    name: organization.name,
  }
}

export function OrganizationEditPage() {
  const t = useTranslate()
  const navigate = useNavigate()
  const notifyError = useNotifyError()
  const { id } = useParams()
  const [organization, setOrganization] = useState<OrganizationDto | null>(null)
  const [isCodeDialogOpen, setIsCodeDialogOpen] = useState(false)

  const loadOrganization = useCallback(async () => {
    if (id === undefined) {
      return
    }

    try {
      const loaded = await getOrganization(id)
      setOrganization(loaded)
    } catch (error) {
      notifyError(error, t('common.messages.errors.generic'))
    }
  }, [id, notifyError, t])

  useEffect(() => {
    void loadOrganization()
  }, [loadOrganization])

  return (
    <main className="page">
      <div className="page-header">
        <h1 className="page-title">{t('common.pages.edit', { entity: t('features.iam.labels.organization') })}</h1>
        <Button onClick={() => navigate(APP_ROUTES.organizations)} type="button" variant="outline">
          <ArrowLeft data-icon="inline-start" />
          {t('common.actions.back')}
        </Button>
      </div>
      <Card>
        <CardContent>
          {organization === null ? (
            <p className="page-subtitle">{t('common.states.loading')}</p>
          ) : (
            <OrganizationEditForm
              key={organization.id}
              onEditCode={() => setIsCodeDialogOpen(true)}
              onSaved={loadOrganization}
              organization={organization}
            />
          )}
        </CardContent>
      </Card>
      {organization !== null && (
        <OrganizationCodeEditDialog
          isOpen={isCodeDialogOpen}
          onClose={() => setIsCodeDialogOpen(false)}
          onSaved={loadOrganization}
          organization={organization}
        />
      )}
    </main>
  )
}

type OrganizationEditFormProps = {
  onEditCode: () => void
  onSaved: () => Promise<void>
  organization: OrganizationDto
}

function OrganizationEditForm({
  onEditCode,
  onSaved,
  organization,
}: OrganizationEditFormProps) {
  const t = useTranslate()
  const notifyError = useNotifyError()
  const { showSuccess } = useToast()
  const { permissions, user } = useAuth()
  const canReadLookups = user?.isSystemAdmin === true || hasPermissionCode(permissions, SHARED_PERMISSIONS.lookups.read)
  const countryLabel = getLookupTypeEnum(LOOKUP_TYPE_ENUM.country, t)
  const subdivisionLabel = getLookupTypeEnum(LOOKUP_TYPE_ENUM.countrySubdivision, t)
  const [loadingCountry, setLoadingCountry] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const {
    formState: { errors },
    control,
    handleSubmit,
    register,
    resetField,
  } = useForm<OrganizationEditForm>({
    defaultValues: toForm(organization),
    resolver: zodResolver(organizationEditSchema, { error: createValidationErrorMap(t) }),
  })

  const countryId = useWatch({ control, name: 'countryLkpId' })

  useEffect(() => {
    if (!canReadLookups) return
    let cancelled = false
    async function loadTestCountry() {
      try {
        const { items } = await getLookupItems({ type: LOOKUP_TYPE_ENUM.country, search: TEST_COUNTRY_CODE })
        const country = items.find(item => item.code === TEST_COUNTRY_CODE)
        if (!cancelled && country) resetField('countryLkpId', { defaultValue: country.id })
      } catch (error) {
        if (!cancelled) notifyError(error, t('common.messages.errors.generic'))
      } finally {
        if (!cancelled) setLoadingCountry(false)
      }
    }
    void loadTestCountry()
    return () => { cancelled = true }
  }, [canReadLookups, notifyError, resetField, t])

  async function handleSave(value: OrganizationEditForm) {
    setIsSaving(true)

    try {
      const message = await updateOrganization(organization.id, {
        [ORGANIZATION_REQUEST_FIELDS.countryLkpId]: organization.countryLkpId,
        [ORGANIZATION_REQUEST_FIELDS.name]: value.name,
        [ORGANIZATION_REQUEST_FIELDS.description]: value.description,
        [ORGANIZATION_REQUEST_FIELDS.isActive]: value.isActive,
        [ORGANIZATION_REQUEST_FIELDS.defaultLanguage]: value.defaultLanguage,
      })
      showSuccess(message)
      await onSaved()
    } catch (error) {
      notifyError(error, t('common.messages.errors.generic'))
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <form noValidate className="edit-form" onSubmit={handleSubmit(handleSave)}>
      <FieldGroup>
        <Field className="code-row" data-disabled>
          <div className="grow-field">
            <FieldLabel>{t('common.labels.code')}</FieldLabel>
            <Input disabled value={organization.code} />
          </div>
          <Button onClick={onEditCode} type="button" variant="outline">
            <Edit data-icon="inline-start" />
            {t('common.actions.editCode')}
          </Button>
        </Field>
        {canReadLookups && (
          <Controller
            control={control}
            name="countryLkpId"
            render={({ field }) => (
              <Field>
                <FieldLabel htmlFor="OrganizationEditPage-countryLkpId">{countryLabel}</FieldLabel>
                <LookupSelect
                  id="OrganizationEditPage-countryLkpId"
                  type={LOOKUP_TYPE_ENUM.country}
                  clearable
                  disabled={isSaving || loadingCountry}
                  placeholder={t('common.actions.select', { label: countryLabel })}
                  onBlur={field.onBlur}
                  onValueChange={field.onChange}
                  ref={field.ref}
                  value={field.value}
                />
              </Field>
            )}
          />
        )}
        {canReadLookups && (
          <Controller
            control={control}
            name="countrySubdivisionLkpId"
            render={({ field }) => (
              <Field>
                <FieldLabel htmlFor="OrganizationEditPage-countrySubdivisionLkpId">{subdivisionLabel}</FieldLabel>
                <LookupSelect
                  id="OrganizationEditPage-countrySubdivisionLkpId"
                  type={LOOKUP_TYPE_ENUM.countrySubdivision}
                  parentId={countryId}
                  clearable
                  disabled={isSaving || !countryId}
                  placeholder={t('common.actions.select', { label: subdivisionLabel })}
                  onBlur={field.onBlur}
                  onValueChange={field.onChange}
                  ref={field.ref}
                  value={field.value}
                />
                <FieldDescription>{t('features.iam.messages.organizations.previewLocation')}</FieldDescription>
              </Field>
            )}
          />
        )}
        <Field data-invalid={errors.name !== undefined}>
          <FieldLabel htmlFor="name">{t('common.labels.name')}</FieldLabel>
          <Input
            aria-invalid={errors.name !== undefined}
            aria-describedby={errors.name ? 'OrganizationEditPage-name-error' : undefined}
            id="name"
            required
            {...register('name')}
          />
          <FieldError id="OrganizationEditPage-name-error">{errors.name?.message}</FieldError>
        </Field>
        <Field data-invalid={errors.description !== undefined}>
          <FieldLabel htmlFor="description">{t('common.labels.description')}</FieldLabel>
          <Textarea
            aria-invalid={errors.description !== undefined}
            aria-describedby={errors.description ? 'OrganizationEditPage-description-error' : undefined}
            id="description"
            required
            {...register('description')}
          />
          <FieldError id="OrganizationEditPage-description-error">{errors.description?.message}</FieldError>
        </Field>
        <Controller
          control={control}
          name="defaultLanguage"
          render={({ field }) => (
            <Field data-invalid={errors.defaultLanguage !== undefined}>
              <FieldLabel htmlFor="OrganizationEditPage-defaultLanguage">{t('common.labels.defaultLanguage')}</FieldLabel>
              <Select
                onBlur={field.onBlur}
                ref={field.ref}
                aria-invalid={errors.defaultLanguage !== undefined}
                aria-describedby={errors.defaultLanguage ? 'OrganizationEditPage-defaultLanguage-error' : undefined}
                id="OrganizationEditPage-defaultLanguage"
                onValueChange={field.onChange}
                options={toTranslatedOptions(LANGUAGE_OPTIONS, t)}
                value={field.value}
              />
              <FieldError id="OrganizationEditPage-defaultLanguage-error">{errors.defaultLanguage?.message}</FieldError>
            </Field>
          )}
        />
        <Controller
          control={control}
          name="isActive"
          render={({ field }) => (
            <Checkbox
              checked={field.value}
              label={t('common.labels.isActive')}
              onCheckedChange={field.onChange}
            />
          )}
        />
      </FieldGroup>
      <div className="form-actions">
        <Button disabled={isSaving} type="submit">{t('common.actions.save')}</Button>
      </div>
    </form>
  )
}
