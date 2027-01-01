import type { ColumnDef } from '@tanstack/react-table'
import type { Translate } from '../../../app/i18n/i18n'
import { Badge } from '../../../components/ui/badge'
import type { LookupLiteDto } from './lookupTypes'
import { getLookupTypeEnum } from './lookupUi'
import { DataTableRowActions } from '../../../components/ui/data-table-row-actions'

type LookupActions = {
  canWrite: (lookup: LookupLiteDto) => boolean
  onView: (lookup: LookupLiteDto) => void
  onEdit: (lookup: LookupLiteDto) => void
  onDelete: (lookup: LookupLiteDto) => void
}

export function createLookupTableColumns(t: Translate, actions: LookupActions): ColumnDef<LookupLiteDto>[] {
  return [
    { accessorKey: 'type', header: t('common.labels.type'), cell: ({ row }) => getLookupTypeEnum(row.original.type, t), enableSorting: false },
    { accessorKey: 'code', header: t('common.labels.code'), enableSorting: false },
    { accessorKey: 'value', header: t('common.labels.value'), enableSorting: false },
    { accessorKey: 'isActive', header: t('common.labels.isActive'), enableSorting: false,
      cell: ({ row }) => <Badge variant={row.original.isActive ? 'active' : 'inactive'}>
        {t(row.original.isActive ? 'common.states.active' : 'common.states.inactive')}
      </Badge> },
    { id: 'actions', header: t('common.labels.actions'), enableHiding: false, enableSorting: false,
      cell: ({ row }) => {
        const lookup = row.original
        const writable = actions.canWrite(lookup)
        return <DataTableRowActions actions={[
          { kind: 'view', label: t('common.actions.view'), onClick: () => actions.onView(lookup) },
          { kind: 'edit', label: t('common.actions.edit'), isVisible: writable, onClick: () => actions.onEdit(lookup) },
          { kind: 'delete', label: t('common.actions.delete'), isVisible: writable, onClick: () => actions.onDelete(lookup) },
        ]} />
      },
    },
  ]
}
