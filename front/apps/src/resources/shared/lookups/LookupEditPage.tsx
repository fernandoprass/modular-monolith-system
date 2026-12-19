import { zodResolver } from '@hookform/resolvers/zod'
import type { ColumnDef, SortingState } from '@tanstack/react-table'
import { useEffect, useState } from 'react'
import { flushSync } from 'react-dom'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { Navigate, useBlocker, useNavigate, useParams } from 'react-router-dom'
import { useTranslate } from '../../../app/i18n/i18n'
import { APP_ROUTES } from '../../../app/routes'
import { useToast } from '../../../app/ToastProvider'
import { useAuth, useNotifyError } from '../../../auth/AuthProvider'
import { Badge } from '../../../components/ui/badge'
import { Button } from '../../../components/ui/button'
import { Card, CardContent } from '../../../components/ui/card'
import { Checkbox } from '../../../components/ui/checkbox'
import { DataTable } from '../../../components/ui/data-table'
import { DataTableRowActions } from '../../../components/ui/data-table-row-actions'
import { ConfirmDialog } from '../../../components/ui/dialog-confirm'
import { Field, FieldError, FieldGroup, FieldLabel } from '../../../components/ui/form'
import { Input } from '../../../components/ui/input'
import { Select } from '../../../components/ui/select'
import { OrganizationSelect } from '../../iam/organizations/OrganizationSelect'
import { LANGUAGE_OPTIONS } from '../../../shared/languages'
import { hasPermissionCode } from '../../../shared/permissions'
import { SHARED_PERMISSIONS } from '../../../shared/sharedConstants'
import { createValidationErrorMap } from '../../../shared/validation'
import { createLookup, getLookup, getLookupItems, getLookupTypes, updateLookup } from './lookupApi'
import { createLookupEditorSchema, toLookupCreateRequest, toLookupForm, toLookupUpdateRequest, type LookupEditorForm, type LookupTranslationForm } from './lookupForm'
import { LookupSelect } from './LookupSelect'
import { LookupTranslationDialog } from './LookupTranslationDialog'
import { type LookupDto, type LookupTypeDto } from './lookupTypes'
import { getLookupTypeEnum } from './lookupUi'

export function LookupEditPage() {
  const { id } = useParams()
  const { permissions, user } = useAuth()
  const isCreate = id === undefined
  const allowed = user?.isSystemAdmin === true || (
    hasPermissionCode(permissions, SHARED_PERMISSIONS.lookups.read) && hasPermissionCode(permissions, isCreate ? SHARED_PERMISSIONS.lookups.create : SHARED_PERMISSIONS.lookups.update))
  if (!allowed) return <Navigate to={APP_ROUTES.lookups} replace />
  if (isCreate) return <LookupCreateLoader key={user?.id} />
  return <LookupEditLoader key={`${user?.id}-${id}`} id={id} />
}

function LookupCreateLoader() {
  const t = useTranslate()
  const navigate = useNavigate()
  const notifyError = useNotifyError()
  const { user } = useAuth()
  const [types, setTypes] = useState<LookupTypeDto[] | null>(null)
  const [failed, setFailed] = useState(false)
  useEffect(() => {
    let cancelled = false
    async function load() {
      try {
        const results = await getLookupTypes()
        if (!cancelled) setTypes(results)
      } catch (error) {
        if (!cancelled) { setFailed(true); notifyError(error, t('common.messages.errors.generic')) }
      }
    }
    void load()
    return () => { cancelled = true }
  }, [notifyError, t])
  const available = types?.filter(type => type.allowTenantEdit && (user?.isSystemAdmin || user?.organizationId))
  if (!available?.length) return <main className="page">
    <p role="status">{t(failed ? 'features.shared.messages.loadFailed' : types ? 'features.shared.messages.noEditableTypes' : 'common.states.loading')}</p>
    <Button variant="outline" onClick={() => navigate(APP_ROUTES.lookups)}>{t('common.actions.back')}</Button>
  </main>
  return <LookupEditForm types={available} />
}

function LookupEditLoader({ id }: { id: string }) {
  const t = useTranslate()
  const navigate = useNavigate()
  const notifyError = useNotifyError()
  const { user } = useAuth()
  const [loaded, setLoaded] = useState<{ lookup: LookupDto; type: LookupTypeDto } | null>(null)
  const [failed, setFailed] = useState(false)
  useEffect(() => {
    let cancelled = false
    async function load() {
      try {
        const lookup = await getLookup(id)
        const { type } = await getLookupItems({ type: lookup.type, parentId: lookup.parentId, includeInactive: true, take: 1 })
        if (!cancelled) setLoaded({ lookup, type })
      } catch (error) {
        if (!cancelled) { setFailed(true); notifyError(error, t('common.messages.errors.generic')) }
      }
    }
    void load()
    return () => { cancelled = true }
  }, [id, notifyError, t])

  if (!loaded) return <main className="page"><p role="status">{t(failed ? 'features.shared.messages.loadFailed' : 'common.states.loading')}</p>
    {failed && <Button variant="outline" onClick={() => navigate(APP_ROUTES.lookups)}>{t('common.actions.back')}</Button>}</main>
  const canEdit = loaded.type.allowTenantEdit && (user?.isSystemAdmin === true || (loaded.lookup.organizationId !== null
    && loaded.lookup.organizationId === user?.organizationId))
  if (!canEdit) return <main className="page"><p>{t('features.shared.messages.cannotEdit')}</p>
    <Button variant="outline" onClick={() => navigate(APP_ROUTES.lookups)}>{t('common.actions.back')}</Button></main>
  return <LookupEditForm key={loaded.lookup.id} lookup={loaded.lookup} types={[loaded.type]} />
}

function LookupEditForm({ lookup, types }: { lookup?: LookupDto; types: LookupTypeDto[] }) {
  const t = useTranslate()
  const navigate = useNavigate()
  const notifyError = useNotifyError()
  const { showSuccess } = useToast()
  const { user, permissions } = useAuth()
  const isCreate = lookup === undefined
  const form = useForm<LookupEditorForm>({ defaultValues: lookup
    ? { ...toLookupForm(lookup), type: lookup.type, organizationId: lookup.organizationId ?? '' }
    : { type: types[0]!.type, organizationId: user?.isSystemAdmin ? '' : user?.organizationId ?? '', parentId: '', isActive: true, translations: [] },
    resolver: zodResolver(createLookupEditorSchema(t, types.filter(item => item.parentType).map(item => item.type)), { error: createValidationErrorMap(t) }) })
  const selectedType = useWatch({ control: form.control, name: 'type' })
  const type = types.find(item => item.type === selectedType)!
  const organizationId = useWatch({ control: form.control, name: 'organizationId' })
  const translations = useWatch({ control: form.control, name: 'translations' })
  const [editing, setEditing] = useState<LookupTranslationForm | null | undefined>(undefined)
  const [removing, setRemoving] = useState<string | null>(null)
  const [sorting, setSorting] = useState<SortingState>([])
  const [discard, setDiscard] = useState(false)
  const { isDirty, isSubmitting } = form.formState

  const [saved, setSaved] = useState(false)
  const blocker = useBlocker(isDirty && !saved)
  useEffect(() => {
    if (blocker.state !== 'blocked') return
    if (window.confirm(t('features.shared.messages.discard'))) blocker.proceed()
    else blocker.reset()
  }, [blocker, t])

  // Router blocker covers Back/Forward, links and programmatic navigation.
  useEffect(() => {
    if (!isDirty) return
    const beforeUnload = (event: BeforeUnloadEvent) => { event.preventDefault(); event.returnValue = '' }
    window.addEventListener('beforeunload', beforeUnload)
    return () => window.removeEventListener('beforeunload', beforeUnload)
  }, [isDirty, t])

  function applyTranslation(value: LookupTranslationForm) {
    const next = editing == null ? [...translations, value]
      : translations.map(item => item.languageCode === editing.languageCode ? value : item)
    form.setValue('translations', next, { shouldDirty: true, shouldValidate: true })
    setEditing(undefined)
  }

  async function save(value: LookupEditorForm) {
    try {
      if (value.parentId) {
        const parent = await getLookup(value.parentId)
        if (parent.id === lookup?.id || parent.organizationId !== (value.organizationId || null) || parent.type !== type.parentType) {
          form.setError('parentId', { message: t('features.shared.messages.invalidParent') })
          return
        }
      }
      const created = isCreate ? await createLookup(toLookupCreateRequest({ ...value,
        organizationId: user?.isSystemAdmin ? value.organizationId : user?.organizationId ?? '' })) : null
      const message = created ? created.message : await updateLookup(lookup!.id, toLookupUpdateRequest(value, lookup!))
      flushSync(() => { setSaved(true); form.reset(value) })
      showSuccess(message || t('features.shared.messages.saved'))
      navigate(created && (user?.isSystemAdmin || hasPermissionCode(permissions, SHARED_PERMISSIONS.lookups.update))
        ? APP_ROUTES.lookupEdit(created.data.id) : APP_ROUTES.lookups)
    } catch (error) { notifyError(error, t('common.messages.errors.generic')) }
  }

  const columns: ColumnDef<LookupTranslationForm>[] = [
    { accessorKey: 'languageCode', header: t('common.labels.language'), cell: ({ row }) => {
      const option = LANGUAGE_OPTIONS.find(item => item.value === row.original.languageCode)
      return option ? t(option.labelKey) : row.original.languageCode
    } },
    { accessorKey: 'code', header: t('common.labels.code') },
    { accessorKey: 'value', header: t('common.labels.value') },
    { accessorKey: 'isActive', header: t('common.labels.isActive'), cell: ({ row }) =>
      <Badge variant={row.original.isActive ? 'active' : 'inactive'}>{t(row.original.isActive ? 'common.states.active' : 'common.states.inactive')}</Badge> },
    { id: 'actions', header: t('common.labels.actions'), enableHiding: false, enableSorting: false,
      cell: ({ row }) => isSubmitting ? null : <DataTableRowActions actions={[
        { kind: 'edit', label: t('common.actions.edit'), onClick: () => setEditing(row.original) },
        { kind: 'delete', label: t('common.actions.remove'), isVisible: translations.length > 1, onClick: () => setRemoving(row.original.languageCode) },
      ]} /> },
  ]

  return <main className="page">
    <div className="page-header"><h1 className="page-title">{t(isCreate ? 'common.pages.create' : 'common.pages.edit', { entity: t('features.shared.labels.lookup') })}</h1>
      <Button type="button" variant="outline" disabled={isSubmitting} onClick={() => navigate(APP_ROUTES.lookups)}>{t('common.actions.back')}</Button>
    </div>
    <form className="edit-form lookup-edit-form" noValidate onSubmit={form.handleSubmit(save, errors => {
      const index = errors.translations?.findIndex?.(error => error !== undefined) ?? -1
      if (index >= 0) setEditing(translations[index])
    })}>
      <fieldset disabled={isSubmitting} className="lookup-edit-fields">
        <Card><CardContent><FieldGroup>
          {isCreate ? <>
            <Controller control={form.control} name="organizationId" render={({ field }) => <Field data-invalid={!!form.formState.errors.organizationId}>
              <FieldLabel htmlFor="lookup-organization">{t('features.shared.labels.organization')}</FieldLabel>
              <OrganizationSelect id="lookup-organization" value={field.value} clearable disabled={isSubmitting}
                ref={field.ref} onBlur={field.onBlur} aria-invalid={!!form.formState.errors.organizationId} aria-describedby="lookup-organization-error"
                onValueChange={value => { field.onChange(value); form.setValue('parentId', '', { shouldDirty: true }) }} />
              {user?.isSystemAdmin && <p className="page-subtitle">{t('features.shared.messages.systemOrganization')}</p>}
              <FieldError id="lookup-organization-error">{form.formState.errors.organizationId?.message}</FieldError>
            </Field>} />
            <Controller control={form.control} name="type" render={({ field }) => <Field>
              <FieldLabel htmlFor="lookup-create-type">{t('common.labels.type')}</FieldLabel>
              <Select id="lookup-create-type" value={field.value} disabled={isSubmitting}
                onValueChange={value => { field.onChange(value); form.setValue('parentId', '', { shouldDirty: true }); form.clearErrors('parentId') }}
                options={types.map(item => ({ value: item.type, label: getLookupTypeEnum(item.type, t) }))} />
            </Field>} />
          </> : <><div className="form-row-two">
            <Field><FieldLabel htmlFor="lookup-type-readonly">{t('common.labels.type')}</FieldLabel>
              <Input id="lookup-type-readonly" disabled value={getLookupTypeEnum(lookup.type, t)} /></Field>
            <Field><FieldLabel htmlFor="lookup-original-code">{t('features.shared.labels.originalCode')}</FieldLabel>
              <Input id="lookup-original-code" disabled value={lookup.code} /></Field>
          </div>
          <Field><FieldLabel htmlFor="lookup-organization">{t('features.shared.labels.organization')}</FieldLabel>
            <Input id="lookup-organization" disabled value={lookup.organizationId ?? t('features.shared.labels.system')} /></Field></>}
          {type.parentType && <Controller control={form.control} name="parentId" render={({ field }) =>
            <Field data-invalid={!!form.formState.errors.parentId}>
              <FieldLabel htmlFor="lookup-parent">{t('features.shared.labels.parent')}</FieldLabel>
              <LookupSelect id="lookup-parent" type={type.parentType!} organizationId={organizationId || undefined} value={field.value} onValueChange={field.onChange}
                onBlur={field.onBlur} ref={field.ref} clearable includeInactive disabled={isSubmitting}
                aria-invalid={!!form.formState.errors.parentId} aria-describedby="lookup-parent-error" />
              <FieldError id="lookup-parent-error">{form.formState.errors.parentId?.message}</FieldError>
            </Field>} />}
          <Controller control={form.control} name="isActive" render={({ field }) =>
            <Checkbox checked={field.value} onCheckedChange={field.onChange} label={t('common.labels.isActive')} />} />
        </FieldGroup></CardContent></Card>
        <section className="template-translations-section">
          <div className="section-header"><h2 className="detail-section-title">{t('features.shared.labels.translations')}</h2>
            <Button type="button" variant="outline" disabled={!LANGUAGE_OPTIONS.some(option => !translations.some(item => item.languageCode === option.value))}
              onClick={() => setEditing(null)}>{t('features.shared.actions.addTranslation')}</Button></div>
          <p className="page-subtitle">{t('features.shared.messages.draft')}</p>
          <DataTable columns={columns} data={translations} getRowId={row => row.languageCode} sorting={sorting} onSortingChange={setSorting}
            isLoading={false} loadingText={t('common.states.loading')} emptyText={t('features.shared.messages.atLeastOne')} />
          <FieldError>{form.formState.errors.translations?.message}</FieldError>
        </section>
        <div className="form-actions">
          <Button type="button" variant="outline" onClick={() => isDirty ? setDiscard(true) : navigate(APP_ROUTES.lookups)}>{t('common.actions.cancel')}</Button>
          <Button type="submit" disabled={isSubmitting || (!isCreate && !isDirty)}>{t('common.actions.save')}</Button>
        </div>
      </fieldset>
    </form>
    <LookupTranslationDialog open={editing !== undefined} translation={editing ?? null} usedLanguages={translations.map(item => item.languageCode)}
      onClose={() => setEditing(undefined)} onApply={applyTranslation} />
    <ConfirmDialog open={removing !== null} onOpenChange={open => !open && setRemoving(null)} title={t('common.actions.remove')}
      backLabel={t('common.actions.cancel')} cancelText={t('common.actions.cancel')} confirmText={t('common.actions.remove')}
      onConfirm={() => {
        if (translations.length > 1) form.setValue('translations', translations.filter(item => item.languageCode !== removing), { shouldDirty: true, shouldValidate: true })
        setRemoving(null)
      }}>{t('features.shared.messages.removeTranslation')}</ConfirmDialog>
    <ConfirmDialog open={discard} onOpenChange={setDiscard} title={t('common.actions.cancel')} backLabel={t('common.actions.cancel')}
      cancelText={t('common.actions.back')} confirmText={t('common.actions.cancel')} onConfirm={() => {
        flushSync(() => setSaved(true))
        navigate(APP_ROUTES.lookups)
      }}>
      {t('features.shared.messages.discard')}
    </ConfirmDialog>
  </main>
}
