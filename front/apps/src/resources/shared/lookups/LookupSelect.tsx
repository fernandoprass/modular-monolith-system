import { useEffect, useRef, useState, type ComponentProps } from 'react'
import { useTranslate } from '../../../app/i18n/i18n'
import { useAuth, useNotifyError } from '../../../auth/AuthProvider'
import { InputSelect, InputSelectTrigger } from '../../../components/ui/input-select'
import type { LanguageCode } from '../../../shared/languages'
import { LookupAddDialog } from './LookupAddDialog'
import { canAddLookup } from './lookupUi'
import { useLookupItems } from './useLookupItems'

export type LookupSelectProps = Pick<ComponentProps<'button'>,
  'id' | 'aria-invalid' | 'aria-describedby' | 'aria-label' | 'onBlur' | 'ref'> & {
  type: string
  parentId?: string | null
  organizationId?: string
  value: string
  onValueChange: (value: string) => void
  disabled?: boolean
  clearable?: boolean
  includeInactive?: boolean
  languageCode?: LanguageCode
  placeholder?: string
  take?: number
}

export function LookupSelect({ type, parentId, organizationId, value, onValueChange, disabled = false,
  clearable = false, includeInactive = false, languageCode, placeholder, take, ...triggerProps }: LookupSelectProps) {
  const t = useTranslate()
  const notifyError = useNotifyError()
  const { user } = useAuth()
  const [adding, setAdding] = useState(false)
  const [search, setSearch] = useState('')
  const context = JSON.stringify([type.trim().toLowerCase(), parentId?.trim() || null, organizationId])
  const previousContext = useRef(context)
  const [searchContext, setSearchContext] = useState(context)
  const contextChanged = searchContext !== context
  const effectiveValue = contextChanged ? '' : value
  const { data, error, isLoading } = useLookupItems({ type, parentId, organizationId,
    search: contextChanged ? '' : search, selectedId: effectiveValue, languageCode, includeInactive, take }, !disabled || effectiveValue.length > 0)

  useEffect(() => {
    if (previousContext.current === context) return
    previousContext.current = context
    setSearch('')
    setSearchContext(context)
    onValueChange('')
  }, [context, onValueChange])

  useEffect(() => {
    if (error) notifyError(error, t('common.messages.errors.generic'))
  }, [error, notifyError, t])

  const options = (data?.items ?? []).map(item => ({
    value: item.id,
    label: data?.type.showCode ? `${item.code} — ${item.value}` : item.value,
  }))

  function handleValueChange(nextValue: string) {
    setSearch('')
    onValueChange(nextValue)
  }

  const allowAdd = !disabled && canAddLookup(data?.type, user)

  return (
    <>
      <InputSelect className="lookup-select-content" clearable={clearable} disabled={disabled || !type.trim()}
        loading={isLoading} onSearchChange={setSearch} onValueChange={handleValueChange} options={options}
        addAction={allowAdd ? { label: t('features.shared.actions.addNew'), onClick: () => setAdding(true) } : undefined}
        placeholder={placeholder ?? t('common.actions.lookupSelect')}
        searchValue={contextChanged ? '' : search} value={effectiveValue}>
        {selectProps => <InputSelectTrigger {...selectProps} {...triggerProps} />}
      </InputSelect>
      {allowAdd && adding && data && (
        <LookupAddDialog codeMaxLength={data.type.codeMaxLength} onClose={() => setAdding(false)} />
      )}
    </>
  )
}
