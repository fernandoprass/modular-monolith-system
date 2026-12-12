import type { ColumnDef } from '@tanstack/react-table'
import type { Translate } from '../../../app/i18n/i18n'
import type { LookupLiteDto } from './lookupTypes'
import { getLookupTypeEnum } from './lookupUi'
import { DataTableRowActions } from '../../../components/ui/data-table-row-actions'

export function createLookupTableColumns(t: Translate, canEdit: (lookup: LookupLiteDto) => boolean, onEdit: (lookup: LookupLiteDto) => void): ColumnDef<LookupLiteDto>[] {
  return [
    { accessorKey: 'type', header: t('common.labels.type'), cell: ({ row }) => getLookupTypeEnum(row.original.type, t), enableSorting: false },
    { accessorKey: 'code', header: t('common.labels.code'), enableSorting: false },
    { accessorKey: 'value', header: t('common.labels.value'), enableSorting: false },
    { accessorKey: 'description', header: t('common.labels.description'), enableSorting: false },
    { accessorKey: 'languageCode', header: t('common.labels.language'), enableSorting: false },
    { id: 'actions', header: t('common.labels.actions'), enableHiding: false, enableSorting: false,
      cell: ({ row }) => <DataTableRowActions actions={[{ kind: 'edit', label: t('common.actions.edit'),
        isVisible: canEdit(row.original), onClick: () => onEdit(row.original) }]} /> },
  ]
}
