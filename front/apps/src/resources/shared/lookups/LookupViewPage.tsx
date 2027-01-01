import type { ColumnDef, SortingState } from '@tanstack/react-table'
import { ArrowLeft } from 'lucide-react'
import { useEffect, useState, type ReactNode } from 'react'
import { Navigate, useNavigate, useParams } from 'react-router-dom'

import { useTranslate } from '../../../app/i18n/i18n'
import { APP_ROUTES } from '../../../app/routes'
import { useAuth, useNotifyError } from '../../../auth/AuthProvider'
import { Badge } from '../../../components/ui/badge'
import { Button } from '../../../components/ui/button'
import { Card, CardContent } from '../../../components/ui/card'
import { DataTable } from '../../../components/ui/data-table'
import { hasPermissionCode } from '../../../shared/permissions'
import { SHARED_PERMISSIONS } from '../../../shared/sharedConstants'
import { getLanguageLabel } from '../../../shared/translatedOptions'
import { getLookup, getLookupItems } from './lookupApi'
import type { LookupDto, LookupParentDto, LookupTranslationDto } from './lookupTypes'
import { getLookupTypeEnum } from './lookupUi'

export function LookupViewPage() {
  const { id } = useParams()
  const { user, permissions } = useAuth()
  if (!id || (!user?.isSystemAdmin && !hasPermissionCode(permissions, SHARED_PERMISSIONS.lookups.read))) {
    return <Navigate to={APP_ROUTES.dashboard} replace />
  }
  return <LookupDetails key={`${user?.id}-${id}`} id={id} />
}

function LookupDetails({ id }: { id: string }) {
  const t = useTranslate()
  const navigate = useNavigate()
  const notifyError = useNotifyError()
  const [lookup, setLookup] = useState<LookupDto | null>(null)
  const [parent, setParent] = useState<LookupParentDto | null>(null)
  const [failed, setFailed] = useState(false)
  const [sorting, setSorting] = useState<SortingState>([])

  useEffect(() => {
    let cancelled = false
    async function load() {
      try {
        const item = await getLookup(id)
        if (cancelled) return
        setLookup(item)
        if (item.parentId) {
          const context = await getLookupItems({ type: item.type, parentId: item.parentId, take: 1 })
          if (!cancelled) setParent(context.parent)
        }
      } catch (error) {
        if (cancelled) return
        setFailed(true)
        notifyError(error, t('common.messages.errors.generic'))
      }
    }
    void load()
    return () => { cancelled = true }
  }, [id, notifyError, t])

  const columns: ColumnDef<LookupTranslationDto>[] = [
    { accessorKey: 'languageCode', header: t('common.labels.language'),
      cell: ({ row }) => getLanguageLabel(row.original.languageCode, t) },
    { accessorKey: 'code', header: t('common.labels.code') },
    { accessorKey: 'value', header: t('common.labels.value') },
    { accessorKey: 'description', header: t('common.labels.description') },
    { accessorKey: 'isActive', header: t('common.labels.status'),
      cell: ({ row }) => <Status active={row.original.isActive} /> },
  ]

  return (
    <main className="page">
      <div className="page-header">
        <h1 className="page-title">{t('common.pages.show', { entity: t('features.shared.labels.lookup') })}</h1>
        <Button type="button" variant="outline" onClick={() => navigate(APP_ROUTES.lookups)}>
          <ArrowLeft data-icon="inline-start" />{t('common.actions.back')}
        </Button>
      </div>
      {!lookup ? <p role="status">{t(failed ? 'features.shared.messages.loadFailed' : 'common.states.loading')}</p> : (
        <>
          <Card>
            <CardContent>
              <div className="detail-grid-two-columns">
                <Detail label={t('common.labels.type')}>{getLookupTypeEnum(lookup.type, t)}</Detail>
                <Detail label={t('features.shared.labels.originalCode')}>{lookup.code}</Detail>
                <Detail label={t('features.shared.labels.organization')}>
                  {lookup.organizationId ?? t('features.shared.labels.system')}
                </Detail>
                <Detail label={t('common.labels.status')}><Status active={lookup.isActive} /></Detail>
                {lookup.parentId && <Detail label={t('features.shared.labels.parent')}>
                  {parent ? `${parent.code} \u2014 ${parent.value}` : lookup.parentId}
                </Detail>}
              </div>
            </CardContent>
          </Card>
          <h2 className="detail-section-title">{t('features.shared.labels.translations')}</h2>
          <DataTable columns={columns} data={lookup.translations} sorting={sorting} onSortingChange={setSorting}
            isLoading={false} loadingText={t('common.states.loading')} emptyText={t('common.messages.lookup.empty')} />
          {lookup.metadata !== null && <>
            <h2 className="detail-section-title">{t('features.shared.labels.metadata')}</h2>
            <pre className="detail-code">{JSON.stringify(lookup.metadata, null, 2)}</pre>
          </>}
        </>
      )}
    </main>
  )
}

function Detail({ label, children }: { label: string; children: ReactNode }) {
  return <div className="detail-field">
    <span className="detail-label">{label}</span>
    <span className="detail-value">{children}</span>
  </div>
}

function Status({ active }: { active: boolean }) {
  const t = useTranslate()
  return <Badge variant={active ? 'active' : 'inactive'}>{t(active ? 'common.states.active' : 'common.states.inactive')}</Badge>
}
