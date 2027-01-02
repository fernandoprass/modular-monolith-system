import type { SortingState } from '@tanstack/react-table'
import { useCallback, useEffect, useMemo, useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'

import { useToast } from '../../../app/ToastProvider'
import { useTranslate } from '../../../app/i18n/i18n'
import { useAuth, useNotifyError } from '../../../auth/AuthProvider'
import { DataTable } from '../../../components/ui/data-table'
import { DataTablePagination } from '../../../components/ui/data-table-pagination'
import { ConfirmDialog } from '../../../components/ui/dialog-confirm'
import { Field, FieldLabel } from '../../../components/ui/form'
import { FilterToolbar } from '../../../components/ui/filter-toolbar'
import { Input } from '../../../components/ui/input'
import { Select } from '../../../components/ui/select'
import { IAM_PERMISSIONS } from '../../../shared/iamConstants'
import { DEFAULT_PAGINATION, type PagedResultDto } from '../../../shared/pagination'
import { hasPermissionCode } from '../../../shared/permissions'
import { deleteOrganization, getOrganizations } from './organizationApi'
import { createOrganizationTableColumns } from './OrganizationListPageColumns'
import { LANGUAGE_CODES, LANGUAGE_OPTIONS, normalizeLanguageCode } from '../../../shared/languages'
import { SHARED_PERMISSIONS } from '../../../shared/sharedConstants'
import { LookupSelect } from '../../shared/lookups/LookupSelect'
import { getCountryNames } from '../../shared/lookups/lookupApi'
import { LOOKUP_TYPE_ENUM } from '../../shared/lookups/lookupTypes'
import { getLookupTypeEnum } from '../../shared/lookups/lookupUi'
import type { OrganizationDto } from './organizationTypes'

const ORGANIZATION_FILTER_VALUES = {
  all: 'all',
} as const

type OrganizationSearchForm = {
  code: string
  isActive: string
  name: string
  countryLkpId: string
}

const EMPTY_ORGANIZATION_SEARCH: OrganizationSearchForm = {
  code: '',
  isActive: ORGANIZATION_FILTER_VALUES.all,
  name: '',
  countryLkpId: '',
}

export function OrganizationListPage() {
  const t = useTranslate()
  const navigate = useNavigate()
  const notifyError = useNotifyError()
  const { showSuccess } = useToast()
  const { permissions, user } = useAuth()
  const canReadLookups = user?.isSystemAdmin === true || hasPermissionCode(permissions, SHARED_PERMISSIONS.lookups.read)
  const language = normalizeLanguageCode(user?.language ?? LANGUAGE_CODES.english)
  const languageCode = LANGUAGE_OPTIONS.find(option => option.value === language)?.value ?? LANGUAGE_CODES.english
  const countryLabel = getLookupTypeEnum(LOOKUP_TYPE_ENUM.country, t)
  const [countryNames, setCountryNames] = useState<ReadonlyMap<string, string>>(new Map())
  const [appliedFilters, setAppliedFilters] = useState<OrganizationSearchForm>(EMPTY_ORGANIZATION_SEARCH)
  const [pageNumber, setPageNumber] = useState<number>(DEFAULT_PAGINATION.pageNumber)
  const [pageSize, setPageSize] = useState<number>(DEFAULT_PAGINATION.pageSize)
  const [result, setResult] = useState<PagedResultDto<OrganizationDto> | null>(null)
  const [isLoading, setIsLoading] = useState(false)
  const [deleteTarget, setDeleteTarget] = useState<OrganizationDto | null>(null)
  const [sorting, setSorting] = useState<SortingState>([])
  const canView = hasPermissionCode(permissions, IAM_PERMISSIONS.organizations.read)
  const canUpdate = hasPermissionCode(permissions, IAM_PERMISSIONS.organizations.write)
  const canDelete = hasPermissionCode(permissions, IAM_PERMISSIONS.organizations.write)
  const { control, handleSubmit, register, reset } = useForm<OrganizationSearchForm>({
    defaultValues: EMPTY_ORGANIZATION_SEARCH,
  })
  const columns = useMemo(() => createOrganizationTableColumns({
    canDelete,
    canUpdate,
    canView,
    countryLabel,
    countryNames,
    navigate,
    setDeleteTarget,
    t,
  }), [canDelete, canUpdate, canView, countryLabel, countryNames, navigate, t])
  const loadOrganizations = useCallback(async (targetPage: number) => {
    setIsLoading(true)

    try {
      setResult(await getOrganizations({
        code: appliedFilters.code,
        isActive: appliedFilters.isActive === ORGANIZATION_FILTER_VALUES.all ? null : appliedFilters.isActive,
        name: appliedFilters.name,
        pageNumber: targetPage,
        pageSize,
        countryLkpId: appliedFilters.countryLkpId || null,
      }))
    } catch (error) {
      notifyError(error, t('common.messages.errors.generic'))
    } finally {
      setIsLoading(false)
    }
  }, [appliedFilters, notifyError, pageSize, t])

  useEffect(() => {
    void loadOrganizations(pageNumber)
  }, [loadOrganizations, pageNumber])

  useEffect(() => {
    if (!canReadLookups) return
    let cancelled = false
    void getCountryNames(languageCode)
      .then(names => { if (!cancelled) setCountryNames(names) })
      .catch(error => { if (!cancelled) notifyError(error, t('common.messages.errors.generic')) })
    return () => { cancelled = true }
  }, [canReadLookups, languageCode, notifyError, t])

  function handleReset() {
    reset(EMPTY_ORGANIZATION_SEARCH)
    setAppliedFilters(EMPTY_ORGANIZATION_SEARCH)
    setPageNumber(DEFAULT_PAGINATION.pageNumber)
  }

  function handleSearch(value: OrganizationSearchForm) {
    setPageNumber(DEFAULT_PAGINATION.pageNumber)
    setAppliedFilters({ ...value })
  }

  function handlePageSizeChange(nextPageSize: number) {
    setPageSize(nextPageSize)
    setPageNumber(DEFAULT_PAGINATION.pageNumber)
  }

  async function handleConfirmDelete() {
    if (deleteTarget === null) {
      return
    }

    try {
      const message = await deleteOrganization(deleteTarget.id)
      showSuccess(message)
      setDeleteTarget(null)
      await loadOrganizations(pageNumber)
    } catch (error) {
      notifyError(error, t('common.messages.errors.generic'))
    }
  }

  const totalPages = result?.totalPages ?? DEFAULT_PAGINATION.pageNumber

  return (
    <main className="page">
      <div className="page-header">
        <h1 className="page-title">{t('features.iam.labels.organizations')}</h1>
      </div>
      <FilterToolbar onReset={handleReset} onSubmit={handleSubmit(handleSearch)}>
        {canReadLookups && (
          <Controller
            control={control}
            name="countryLkpId"
            render={({ field }) => (
              <Field>
                <FieldLabel htmlFor="organization-filter-country">{countryLabel}</FieldLabel>
                <LookupSelect
                  id="organization-filter-country"
                  type={LOOKUP_TYPE_ENUM.country}
                  clearable
                  languageCode={languageCode}
                  placeholder={t('common.actions.all')}
                  onBlur={field.onBlur}
                  onValueChange={field.onChange}
                  ref={field.ref}
                  value={field.value}
                />
              </Field>
            )}
          />
        )}
        <Field>
          <FieldLabel htmlFor="code">{t('common.labels.code')}</FieldLabel>
          <Input id="code" {...register('code')} />
        </Field>
        <Field>
          <FieldLabel htmlFor="name">{t('common.labels.name')}</FieldLabel>
          <Input id="name" {...register('name')} />
        </Field>
        <Controller
          control={control}
          name="isActive"
          render={({ field }) => (
            <Field>
              <FieldLabel>{t('common.labels.isActive')}</FieldLabel>
              <Select
                onValueChange={field.onChange}
                options={[
                  { label: t('common.actions.all'), value: ORGANIZATION_FILTER_VALUES.all },
                  { label: t('common.states.active'), value: 'true' },
                  { label: t('common.states.inactive'), value: 'false' },
                ]}
                value={field.value}
              />
            </Field>
          )}
        />
      </FilterToolbar>

      <DataTable
        columns={columns}
        data={result?.items ?? []}
        emptyText={t('common.states.noResults', { entities: t('app.entities.organizations') })}
        isLoading={isLoading}
        loadingText={t('common.states.loading')}
        onSortingChange={setSorting}
        sorting={sorting}
      />

      <DataTablePagination
        onPageChange={setPageNumber}
        onPageSizeChange={handlePageSizeChange}
        pageNumber={result?.pageNumber ?? pageNumber}
        pageSize={pageSize}
        totalCount={result?.totalCount ?? 0}
        totalPages={totalPages}
      />

      <ConfirmDialog
        cancelText={t('common.actions.cancel')}
        backLabel={t('common.actions.back')}
        confirmText={t('common.actions.delete')}
        onConfirm={() => void handleConfirmDelete()}
        onOpenChange={(open) => !open && setDeleteTarget(null)}
        open={deleteTarget !== null}
        title={t('common.actions.delete')}
      >
        <p>{t('common.messages.confirmations.delete', { entity: t('app.entities.organization') })}</p>
      </ConfirmDialog>
    </main>
  )
}
