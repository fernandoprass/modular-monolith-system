import * as React from "react";
import { useTranslate } from '../../app/i18n/i18n';
import type { SelectOption, SetState } from "../../types";
import { CheckIcon, ChevronDown, Plus, X } from "lucide-react";
import { cn } from "../../lib/utils";
import { Button } from "../../components/ui/button";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
} from "../../components/ui/command";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "../../components/ui/popover";
import { Separator } from "../../components/ui/separator";

export interface InputSelectProvided {
  options: SelectOption[];
  onValueChange?: (v: string) => void;
  placeholder: string;
  clearable: boolean;
  disabled: boolean;
  selectedValue: string;
  setSelectedValue: SetState<string>;
  isPopoverOpen: boolean;
  setIsPopoverOpen: SetState<boolean>;
  onOptionSelect: (v: string) => void;
  onClearAllOptions: () => void;
}

export const InputSelect: React.FC<{
  options: SelectOption[];
  value?: string;
  onValueChange?: (v: string) => void;
  placeholder?: string;
  clearable?: boolean;
  disabled?: boolean;
  className?: string;
  searchValue?: string;
  loading?: boolean;
  addAction?: { label: string; onClick: () => void };
  onSearchChange?: (v: string) => void;
  style?: React.CSSProperties;
  children: (v: InputSelectProvided) => React.ReactNode;
}> = ({
  options,
  value = "",
  onValueChange,
  placeholder,
  clearable = false,
  disabled = false,
  className,
  searchValue,
  loading = false,
  addAction,
  onSearchChange,
  children,
  ...restProps
}) => {
  const t = useTranslate();
  const [selectedValue, setSelectedValue] = React.useState<string>(value);
  const [isPopoverOpen, setIsPopoverOpen] = React.useState(false);

  const onOptionSelect = (option: string) => {
    setSelectedValue(option);
    onValueChange?.(option);
    setIsPopoverOpen(false);
  };

  const onClearAllOptions = () => {
    setSelectedValue("");
    onValueChange?.("");
    setIsPopoverOpen(false);
  };

  React.useEffect(() => {
    setSelectedValue(value);
  }, [value])

  return (
    <Popover open={isPopoverOpen} onOpenChange={setIsPopoverOpen}>
      <PopoverTrigger asChild>
        {children({
          options,
          onValueChange,
          placeholder: placeholder ?? t('common.actions.lookupSelect'),
          clearable,
          disabled,
          selectedValue,
          setSelectedValue,
          isPopoverOpen,
          setIsPopoverOpen,
          onOptionSelect,
          onClearAllOptions,
        })}
      </PopoverTrigger>
      <PopoverContent
        className={cn("input-select-content p-0", className)}
        align="start"
        onEscapeKeyDown={() => setIsPopoverOpen(false)}
        {...restProps}
      >
        <Command shouldFilter={false}>
          <CommandInput
            onValueChange={onSearchChange}
            placeholder={t('common.actions.lookupSearch')}
            value={searchValue}
          />
          <CommandList aria-busy={loading} className="max-h-[unset] overflow-y-hidden">
            {loading ? <div role="status" className="py-6 text-center text-sm">{t('common.states.loading')}</div> : <>
            <CommandEmpty>{t('common.messages.lookup.empty')}</CommandEmpty>
            <CommandGroup className="max-h-[16rem] min-h-[10rem] overflow-y-auto">
              {options.map((option) => {
                const isSelected = selectedValue === option.value;
                return (
                  <CommandItem
                    key={option.value}
                    value={option.value}
                    onSelect={() => onOptionSelect(option.value)}
                    className="cursor-pointer"
                  >
                    <div
                      className={cn(
                        "mr-1 flex h-4 w-4 items-center justify-center",
                        isSelected ? "text-primary" : "invisible"
                      )}
                    >
                    <CheckIcon className="w-4 h-4" />
                    </div>
                    {option.icon && (
                      <option.icon className="w-4 h-4 mr-2 text-muted-foreground" />
                    )}
                    <span className="truncate" title={option.label}>{option.label}</span>
                  </CommandItem>
                );
              })}
            </CommandGroup>
            </>}
          </CommandList>
        </Command>
        {addAction && !disabled && (
          <div className="input-select-footer">
            <Button type="button" variant="ghost" aria-haspopup="dialog" onClick={() => {
              setIsPopoverOpen(false);
              addAction.onClick();
            }}>
              <Plus data-icon="inline-start" />
              {addAction.label}
            </Button>
          </div>
        )}
      </PopoverContent>
    </Popover>
  );
};
InputSelect.displayName = "InputSelect";

export const InputSelectTrigger = React.forwardRef<
  HTMLButtonElement,
  InputSelectProvided & Pick<React.ComponentProps<"button">, "id" | "aria-invalid" | "aria-describedby" | "aria-label" | "onBlur"> & {
    className?: string;
    children?: (v: SelectOption) => React.ReactNode;
    style?: React.CSSProperties;
  }
>(
  (
    {
      options,
      placeholder,
      clearable,
      disabled,
      selectedValue,
      setIsPopoverOpen,
      onClearAllOptions,
      className,
      style,
      children,
      id,
      'aria-invalid': ariaInvalid,
      'aria-describedby': ariaDescribedBy,
      'aria-label': ariaLabel,
      onBlur,
    },
    ref,
  ) => {
    const onTogglePopover = () => {
      setIsPopoverOpen((prev) => !prev);
    };

    return (
      <Button
        id={id}
        aria-invalid={ariaInvalid}
        aria-describedby={ariaDescribedBy}
        aria-label={ariaLabel}
        onBlur={onBlur}
        ref={ref}
        onClick={onTogglePopover}
        variant="outline"
        type="button"
        disabled={disabled}
        className={cn(
          "input-select-trigger flex h-11 w-full items-center justify-between p-1 [&_svg]:pointer-events-auto",
          "hover:bg-transparent",
          disabled && "[&_svg]:pointer-events-none",
          className,
        )}
        style={style}
      >
        {selectedValue ? (
          <div className="input-select-trigger-content flex items-center justify-between w-full min-w-0">
            <div className="input-select-trigger-label flex flex-1 items-center px-2 min-w-0">
              {[selectedValue].map((value, index) => {
                const option = options.find((o) => o.value === value);

                if (!option) {
                  return <div key={`${index}-${value}`}></div>;
                }

                if (children) {
                  return <div key={`${index}-${value}`}>{children(option)}</div>;
                }

                return (
                  <div key={`${index}-${value}`} className={cn("input-select-trigger-text text-foreground truncate")}>
                    {option?.icon && <option.icon className="mr-1 h-3.5 w-3.5" />}
                    {option?.label}
                  </div>
                );
              })}
            </div>
            <div className="flex shrink-0 items-center justify-between">
              {selectedValue && clearable && (
                <>
                  <X
                    className={cn(
                      "mx-1 h-4 cursor-pointer text-muted-foreground",
                    )}
                    onClick={(e) => {
                      e.stopPropagation();
                      onClearAllOptions();
                    }}
                  />
                  <Separator orientation="vertical" className="flex h-full min-h-6" />
                </>
              )}
              <ChevronDown className="h-4 mx-1 cursor-pointer text-muted-foreground" />
            </div>
          </div>
        ) : (
          <div className="flex items-center justify-between w-full mx-auto">
            <span className="mx-3 select-placeholder">{placeholder}</span>
            <ChevronDown className="h-4 mx-1 cursor-pointer text-muted-foreground" />
          </div>
        )}
      </Button>
    );
  },
);
InputSelectTrigger.displayName = "InputSelectTrigger";
