import type { SortingState } from '@tanstack/react-table'
import { useCallback, useEffect, useMemo, useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { Navigate, useNavigate } from 'react-router-dom'
import { useTranslate } from '../../../app/i18n/i18n'
import { useToast } from '../../../app/ToastProvider'
import { ConfirmDialog } from '../../../components/ui/dialog-confirm'
import { APP_ROUTES } from '../../../app/routes'
import { useAuth, useNotifyError } from '../../../auth/AuthProvider'
import { DataTable } from '../../../components/ui/data-table'
import { Button } from '../../../components/ui/button'
import { DataTablePagination } from '../../../components/ui/data-table-pagination'
import { FilterToolbar } from '../../../components/ui/filter-toolbar'
import { Field, FieldLabel } from '../../../components/ui/form'
import { Input } from '../../../components/ui/input'
import { Select } from '../../../components/ui/select'
import { LANGUAGE_CODES, LANGUAGE_OPTIONS, normalizeLanguageCode, type LanguageCode } from '../../../shared/languages'
import { DEFAULT_PAGINATION, type PagedResultDto } from '../../../shared/pagination'
import { hasPermissionCode } from '../../../shared/permissions'
import { SHARED_PERMISSIONS } from '../../../shared/sharedConstants'
import { deleteLookup, getLookups, getLookupTypes } from './lookupApi'
import { createLookupTableColumns } from './LookupListPageColumns'
import { LOOKUP_FILTER_VALUES, type LookupTypeDto, type LookupLiteDto, type LookupSearchForm } from './lookupTypes'
import { getLookupTypeEnum } from './lookupUi'
import { OrganizationSelect } from '../../iam/organizations/OrganizationSelect'
import { LookupSelect } from './LookupSelect'

const EMPTY_LOOKUP_SEARCH: LookupSearchForm = {
  code: '', parentId: '', type: LOOKUP_FILTER_VALUES.all, value: '', isActive: 'all', organizationId: '',
}

export function LookupListPage() {
  const { permissions, user } = useAuth()
  const isSystemAdmin = user?.isSystemAdmin === true
  const canRead = isSystemAdmin || hasPermissionCode(permissions, SHARED_PERMISSIONS.lookups.read)
  const language = normalizeLanguageCode(user?.language ?? LANGUAGE_CODES.english)
  const defaultLanguage = LANGUAGE_OPTIONS.find(option => option.value === language)?.value ?? LANGUAGE_CODES.english

  if (!canRead) return <Navigate to={APP_ROUTES.dashboard} replace />

  return <LookupSearchPage key={`${user?.id}-${defaultLanguage}-${isSystemAdmin}`} defaultLanguage={defaultLanguage} isSystemAdmin={isSystemAdmin} />
}

function LookupSearchPage({ defaultLanguage, isSystemAdmin }: { defaultLanguage: LanguageCode; isSystemAdmin: boolean }) {
  const navigate = useNavigate()
  const { permissions, user } = useAuth()
  const organizationId = user?.organizationId
  const canWrite = isSystemAdmin || hasPermissionCode(permissions, SHARED_PERMISSIONS.lookups.write)
  const { showSuccess } = useToast()
  const [deleteTarget, setDeleteTarget] = useState<LookupLiteDto | null>(null)
  const [isDeleting, setIsDeleting] = useState(false)
  const t = useTranslate()
  const notifyError = useNotifyError()
  const emptySearch = EMPTY_LOOKUP_SEARCH
  const [appliedFilters, setAppliedFilters] = useState<LookupSearchForm>(emptySearch)
  const [pageNumber, setPageNumber] = useState<number>(DEFAULT_PAGINATION.pageNumber)
  const [pageSize, setPageSize] = useState<number>(DEFAULT_PAGINATION.pageSize)
  const [result, setResult] = useState<PagedResultDto<LookupLiteDto> | null>(null)
  const [isLoading, setIsLoading] = useState(false)
  const [types, setTypes] = useState<LookupTypeDto[]>([])
  const [sorting, setSorting] = useState<SortingState>([])
  const { control, handleSubmit, register, reset, setValue } = useForm<LookupSearchForm>({ defaultValues: emptySearch })
  const selectedType = useWatch({ control, name: 'type' })
  const selectedOrganizationId = useWatch({ control, name: 'organizationId' })
  const parentType = types.find(type => type.type === selectedType)?.parentType ?? ''
  const canWriteLookup = useCallback((lookup: LookupLiteDto) =>
    canWrite && types.some(type => type.type === lookup.type && type.allowTenantEdit) &&
    (isSystemAdmin || (lookup.organizationId !== null && lookup.organizationId === organizationId)),
  [canWrite, types, isSystemAdmin, organizationId])
  const columns = useMemo(() => createLookupTableColumns(t, {
    canWrite: canWriteLookup,
    onView: lookup => navigate(APP_ROUTES.lookupView(lookup.id)),
    onEdit: lookup => navigate(APP_ROUTES.lookupEdit(lookup.id)),
    onDelete: setDeleteTarget,
  }), [t, canWriteLookup, navigate])

  const loadLookups = useCallback(async (isCurrent: () => boolean) => {
    setIsLoading(true)
    try {
      const loaded = await getLookups({ ...appliedFilters, languageCode: defaultLanguage, type: isSystemAdmin ? appliedFilters.type : LOOKUP_FILTER_VALUES.all, pageNumber, pageSize })
      if (isCurrent()) setResult(loaded)
    } catch (error) {
      if (isCurrent()) {
        setResult(null)
        notifyError(error, t('common.messages.errors.generic'))
      }
    } finally {
      if (isCurrent()) setIsLoading(false)
    }
  }, [appliedFilters, defaultLanguage, isSystemAdmin, notifyError, pageNumber, pageSize, t])

  useEffect(() => {
    let cancelled = false
    void loadLookups(() => !cancelled)
    return () => { cancelled = true }
  }, [loadLookups])

  useEffect(() => {
    let cancelled = false
    void getLookupTypes().then(items => { if (!cancelled) setTypes(items) })
      .catch(error => { if (!cancelled) notifyError(error, t('common.messages.errors.generic')) })
    return () => { cancelled = true }
  }, [notifyError, t])

  async function handleDelete() {
    if (!deleteTarget || isDeleting || !canWriteLookup(deleteTarget)) return
    setIsDeleting(true)
    try {
      const message = await deleteLookup(deleteTarget.id)
      showSuccess(message || t('features.shared.messages.deleted'))
      setDeleteTarget(null)
      if (result?.items.length === 1 && pageNumber > DEFAULT_PAGINATION.pageNumber) {
        setPageNumber(pageNumber - 1)
      } else {
        setAppliedFilters(current => ({ ...current }))
      }
    } catch (error) {
      notifyError(error, t('common.messages.errors.generic'))
    } finally {
      setIsDeleting(false)
    }
  }

  function handleSearch(value: LookupSearchForm) {
    setPageNumber(DEFAULT_PAGINATION.pageNumber)
    setAppliedFilters({ ...value })
  }

  function handleReset() {
    reset(emptySearch)
    setAppliedFilters({ ...emptySearch })
    setPageNumber(DEFAULT_PAGINATION.pageNumber)
  }

  function handlePageSizeChange(value: number) {
    setPageSize(value)
    setPageNumber(DEFAULT_PAGINATION.pageNumber)
  }

  return (
    <main className="page">
      <div className="page-header"><h1 className="page-title">{t('features.shared.labels.lookups')}</h1>
        {canWrite &&
          <Button disabled={!types.some(type => type.allowTenantEdit) || (!isSystemAdmin && !organizationId)}
            onClick={() => navigate(APP_ROUTES.lookupCreate)}>{t('common.actions.create')}</Button>}
      </div>
      <FilterToolbar onReset={handleReset} onSubmit={handleSubmit(handleSearch)}>
        {isSystemAdmin && <Controller control={control} name="organizationId" render={({ field }) => <Field>
          <FieldLabel htmlFor="lookup-filter-organization">{t('features.shared.labels.organization')}</FieldLabel>
          <OrganizationSelect id="lookup-filter-organization" clearable value={field.value} onValueChange={value => {
            field.onChange(value)
            setValue('parentId', '')
          }} />
        </Field>} />}
        <Controller control={control} name="isActive" render={({ field }) => <Field>
          <FieldLabel htmlFor="lookup-status">{t('common.labels.isActive')}</FieldLabel>
          <Select id="lookup-status" value={field.value} onValueChange={field.onChange} options={[
            { value: 'all', label: t('common.actions.all') },
            { value: 'true', label: t('common.states.active') },
            { value: 'false', label: t('common.states.inactive') },
          ]} />
        </Field>} />
        {isSystemAdmin && <Controller control={control} name="type" render={({ field }) => (
          <Field>
            <FieldLabel htmlFor="lookup-type">{t('common.labels.type')}</FieldLabel>
            <Select id="lookup-type" onValueChange={value => {
              field.onChange(value)
              setValue('parentId', '')
            }} value={field.value} options={[
              { label: t('common.actions.all'), value: LOOKUP_FILTER_VALUES.all },
              ...types.map(item => ({ label: getLookupTypeEnum(item.type, t), value: item.type })),
            ]} />
          </Field>
        )} />}
        {isSystemAdmin && <Controller control={control} name="parentId" render={({ field }) => (
          <Field>
            <FieldLabel htmlFor="lookup-filter-parent">{t('features.shared.labels.parent')}</FieldLabel>
            <LookupSelect id="lookup-filter-parent" type={parentType} disabled={!parentType} clearable includeInactive
              organizationId={selectedOrganizationId || undefined} languageCode={defaultLanguage}
              value={field.value} onValueChange={field.onChange} />
          </Field>
        )} />}
        <Field>
          <FieldLabel htmlFor="lookup-code">{t('common.labels.code')}</FieldLabel>
          <Input id="lookup-code" {...register('code')} />
        </Field>
        <Field>
          <FieldLabel htmlFor="lookup-value">{t('common.labels.value')}</FieldLabel>
          <Input id="lookup-value" {...register('value')} />
        </Field>
      </FilterToolbar>
      <DataTable columns={columns} data={result?.items ?? []} emptyText={t('common.states.noResults', { entities: t('app.entities.lookups') })}
        isLoading={isLoading} loadingText={t('common.states.loading')} onSortingChange={setSorting} sorting={sorting} />
      <DataTablePagination onPageChange={setPageNumber} onPageSizeChange={handlePageSizeChange}
        pageNumber={result?.pageNumber ?? pageNumber} pageSize={pageSize} totalCount={result?.totalCount ?? 0} totalPages={result?.totalPages ?? 0} />
      <ConfirmDialog
        open={deleteTarget !== null && canWriteLookup(deleteTarget)}
        onOpenChange={open => { if (!open && !isDeleting) setDeleteTarget(null) }}
        title={t('common.actions.delete')}
        backLabel={t('common.actions.close')}
        cancelText={t('common.actions.cancel')}
        confirmText={t('common.actions.delete')}
        onConfirm={handleDelete}
      >
        {deleteTarget && t('features.shared.messages.deleteLookup', { code: deleteTarget.code, value: deleteTarget.value })}
      </ConfirmDialog>
    </main>
  )
}
