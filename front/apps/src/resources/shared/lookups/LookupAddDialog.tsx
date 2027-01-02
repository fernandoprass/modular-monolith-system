import { zodResolver } from '@hookform/resolvers/zod'
import { Description } from '@radix-ui/react-dialog'
import { useId } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'

import { useTranslate } from '../../../app/i18n/i18n'
import { Button } from '../../../components/ui/button'
import { Dialog } from '../../../components/ui/dialog-confirm'
import { Field, FieldError, FieldGroup, FieldLabel } from '../../../components/ui/form'
import { Input } from '../../../components/ui/input'
import { Textarea } from '../../../components/ui/textarea'
import { createValidationErrorMap } from '../../../shared/validation'

type LookupAddDialogProps = {
  codeMaxLength: number
  onClose: () => void
}

export function LookupAddDialog({ codeMaxLength, onClose }: LookupAddDialogProps) {
  const t = useTranslate()
  const id = useId()
  const schema = z.object({
    code: z.string().trim().min(1).max(codeMaxLength),
    description: z.string().trim().min(1),
  })
  const { register, handleSubmit, formState: { errors } } = useForm<z.infer<typeof schema>>({
    defaultValues: { code: '', description: '' },
    resolver: zodResolver(schema, { error: createValidationErrorMap(t) }),
  })

  return (
    <Dialog open onOpenChange={open => { if (!open) onClose() }}
      backLabel={t('common.actions.close')} title={t('features.shared.actions.addNew')}>
      <form className="edit-form dialog-body" noValidate onSubmit={event => {
        // React portal events also reach the form containing the lookup selector.
        event.stopPropagation()
        void handleSubmit(() => onClose())(event)
      }}>
        <Description className="page-subtitle">{t('features.shared.messages.addPreview')}</Description>
        <FieldGroup>
          <Field data-invalid={!!errors.code}>
            <FieldLabel htmlFor={id + '-code'}>{t('common.labels.code')}</FieldLabel>
            <Input id={id + '-code'} {...register('code')} required
              aria-invalid={!!errors.code} aria-describedby={id + '-code-error'} />
            <FieldError id={id + '-code-error'}>{errors.code?.message}</FieldError>
          </Field>
          <Field data-invalid={!!errors.description}>
            <FieldLabel htmlFor={id + '-description'}>{t('common.labels.description')}</FieldLabel>
            <Textarea id={id + '-description'} {...register('description')} required
              aria-invalid={!!errors.description} aria-describedby={id + '-description-error'} />
            <FieldError id={id + '-description-error'}>{errors.description?.message}</FieldError>
          </Field>
        </FieldGroup>
        <div className="form-actions">
          <Button type="button" variant="outline" onClick={onClose}>{t('common.actions.cancel')}</Button>
          <Button type="submit">{t('common.actions.add')}</Button>
        </div>
      </form>
    </Dialog>
  )
}
