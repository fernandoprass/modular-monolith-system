using System.Runtime.CompilerServices;

namespace Shared.Domain.Messages;

public sealed class SharedTranslatedMessagesProvider : BaseTranslatedMessagesProvider
{
   public const string LookupConcurrencyError = nameof(LookupConcurrencyError);
   public const string LookupInvalidCodeError = nameof(LookupInvalidCodeError);
   public const string LookupInvalidTranslationsError = nameof(LookupInvalidTranslationsError);
   public const string LookupInvalidParentError = nameof(LookupInvalidParentError);
   public const string LookupDuplicateCodeError = nameof(LookupDuplicateCodeError);
   public const string LookupInvalidPageError = nameof(LookupInvalidPageError);
   public const string FailedToRecordDataError = nameof(FailedToRecordDataError);
   public const string NotFoundError = nameof(NotFoundError);
   public const string NotFoundDetailedError = nameof(NotFoundDetailedError);
   public const string UnauthorizedAccessError = nameof(UnauthorizedAccessError);
   public const string InvalidLanguageError = nameof(InvalidLanguageError);
   public const string ParameterDuplicatedError = nameof(ParameterDuplicatedError);
   public const string ParameterNotOwnerEditableError = nameof(ParameterNotOwnerEditableError);
   public const string ParameterInvalidValueFormatError = nameof(ParameterInvalidValueFormatError);
   public const string ParameterInvalidValueError = nameof(ParameterInvalidValueError);
   public const string ParameterInvalidKeyFormatError = nameof(ParameterInvalidKeyFormatError);
   public const string SuccessInfo = nameof(SuccessInfo);
   public const string CrudCreatedSuccessInfo = nameof(CrudCreatedSuccessInfo);
   public const string CrudUpdatedSuccessInfo = nameof(CrudUpdatedSuccessInfo);
   public const string CrudDeletedSuccessInfo = nameof(CrudDeletedSuccessInfo);

   public static SharedTranslatedMessagesProvider Instance { get; } = new();

   private SharedTranslatedMessagesProvider()
   {
      AddErrorMessageTranslations();

      AddInfoMessageTranslations();

      AddVariableTranslations();
   }

   private void AddInfoMessageTranslations()
   {
      AddTranslation(CrudCreatedSuccessInfo, LanguageOptions.English, "{entity} created successfully.");
      AddTranslation(CrudCreatedSuccessInfo, LanguageOptions.Spanish, "Operación de creación completada para {entity}.");
      AddTranslation(CrudCreatedSuccessInfo, LanguageOptions.PortugueseBrazil, "{entity} criado(a) com sucesso.");

      AddTranslation(CrudUpdatedSuccessInfo, LanguageOptions.English, "{entity} updated successfully.");
      AddTranslation(CrudUpdatedSuccessInfo, LanguageOptions.Spanish, "Operación de actualización completada para {entity}.");
      AddTranslation(CrudUpdatedSuccessInfo, LanguageOptions.PortugueseBrazil, "{entity} atualizado(a) com sucesso.");

      AddTranslation(CrudDeletedSuccessInfo, LanguageOptions.English, "{entity} deleted successfully.");
      AddTranslation(CrudDeletedSuccessInfo, LanguageOptions.Spanish, "{entity} eliminado(a) con éxito.");
      AddTranslation(CrudDeletedSuccessInfo, LanguageOptions.PortugueseBrazil, "{entity} excluído(a) com sucesso.");

      AddTranslation(SuccessInfo, LanguageOptions.English, "Operation completed successfully.");
      AddTranslation(SuccessInfo, LanguageOptions.Spanish, "Operación completada con éxito.");
      AddTranslation(SuccessInfo, LanguageOptions.PortugueseBrazil, "Operação concluída com sucesso.");
   }

   private void AddErrorMessageTranslations()
   {
      AddTranslation(LookupInvalidCodeError, LanguageOptions.English, "The code does not match the lookup type format or maximum length.");
      AddTranslation(LookupInvalidCodeError, LanguageOptions.Spanish, "El código no cumple el formato o la longitud máxima del tipo.");
      AddTranslation(LookupInvalidCodeError, LanguageOptions.PortugueseBrazil, "O código não corresponde ao formato ou tamanho máximo do tipo.");

      AddTranslation(LookupConcurrencyError, LanguageOptions.English, "This lookup changed. Reload it before saving.");
      AddTranslation(LookupConcurrencyError, LanguageOptions.Spanish, "Este registro cambió. Vuelva a cargarlo antes de guardar.");
      AddTranslation(LookupConcurrencyError, LanguageOptions.PortugueseBrazil, "Este registro mudou. Recarregue antes de salvar.");

      AddTranslation(LookupInvalidTranslationsError, LanguageOptions.English, "Provide at least one translation, with one entry per language.");
      AddTranslation(LookupInvalidTranslationsError, LanguageOptions.Spanish, "Indique al menos una traducción, con una entrada por idioma.");
      AddTranslation(LookupInvalidTranslationsError, LanguageOptions.PortugueseBrazil, "Informe ao menos uma tradução, com uma entrada por idioma.");

      AddTranslation(LookupInvalidParentError, LanguageOptions.English, "The parent must exist in the same organization scope and must not create a cycle.");
      AddTranslation(LookupInvalidParentError, LanguageOptions.Spanish, "El padre debe existir en el mismo ámbito de organización y no puede crear un ciclo.");
      AddTranslation(LookupInvalidParentError, LanguageOptions.PortugueseBrazil, "O pai deve existir no mesmo escopo da organização e não pode criar um ciclo.");

      AddTranslation(LookupDuplicateCodeError, LanguageOptions.English, "A lookup code or translation code already exists in this type, parent and organization scope.");
      AddTranslation(LookupDuplicateCodeError, LanguageOptions.Spanish, "Ya existe un código de registro o traducción en este tipo, padre y organización.");
      AddTranslation(LookupDuplicateCodeError, LanguageOptions.PortugueseBrazil, "Já existe um código de registro ou tradução neste tipo, pai e organização.");

      AddTranslation(LookupInvalidPageError, LanguageOptions.English, "The requested page is outside the supported range.");
      AddTranslation(LookupInvalidPageError, LanguageOptions.Spanish, "La página solicitada está fuera del rango permitido.");
      AddTranslation(LookupInvalidPageError, LanguageOptions.PortugueseBrazil, "A página solicitada está fora do intervalo permitido.");

      AddTranslation(FailedToRecordDataError, LanguageOptions.English, "Failed to record data.");
      AddTranslation(FailedToRecordDataError, LanguageOptions.Spanish, "No se pudieron registrar los datos.");
      AddTranslation(FailedToRecordDataError, LanguageOptions.PortugueseBrazil, "Falha ao registrar os dados.");

      AddTranslation(NotFoundError, LanguageOptions.English, "The requested resource was not found.");
      AddTranslation(NotFoundError, LanguageOptions.Spanish, "No se encontró el recurso solicitado.");
      AddTranslation(NotFoundError, LanguageOptions.PortugueseBrazil, "O recurso solicitado não foi encontrado.");

      AddTranslation(NotFoundDetailedError, LanguageOptions.English, "{entity} not found.");
      AddTranslation(NotFoundDetailedError, LanguageOptions.Spanish, "{entity} no encontrado.");
      AddTranslation(NotFoundDetailedError, LanguageOptions.PortugueseBrazil, "{entity} não encontrado(a).");

      AddTranslation(UnauthorizedAccessError, LanguageOptions.English, "You do not have permission to access this resource.");
      AddTranslation(UnauthorizedAccessError, LanguageOptions.Spanish, "No tiene permiso para acceder a este recurso.");
      AddTranslation(UnauthorizedAccessError, LanguageOptions.PortugueseBrazil, "Você não tem permissão para acessar este recurso.");

      AddTranslation(InvalidLanguageError, LanguageOptions.English, "The language '{language}' is not supported.");
      AddTranslation(InvalidLanguageError, LanguageOptions.Spanish, "El idioma '{language}' no es compatible.");
      AddTranslation(InvalidLanguageError, LanguageOptions.PortugueseBrazil, "O idioma '{language}' não é suportado.");

      AddTranslation(ParameterDuplicatedError, LanguageOptions.English, "A parameter with Module '{module}', Group '{group}' and Name '{name}' already exists.");
      AddTranslation(ParameterDuplicatedError, LanguageOptions.Spanish, "Ya existe un parámetro con Módulo '{module}', Grupo '{group}' y Nombre '{name}'.");
      AddTranslation(ParameterDuplicatedError, LanguageOptions.PortugueseBrazil, "Já existe um parâmetro com Módulo '{module}', Grupo '{group}' e Nome '{name}'.");

      AddTranslation(ParameterNotOwnerEditableError, LanguageOptions.English, "This parameter is not editable by owners.");
      AddTranslation(ParameterNotOwnerEditableError, LanguageOptions.Spanish, "Este parámetro no puede ser editado por propietarios.");
      AddTranslation(ParameterNotOwnerEditableError, LanguageOptions.PortugueseBrazil, "Este parâmetro não pode ser editado por proprietários.");

      AddTranslation(ParameterInvalidValueFormatError, LanguageOptions.English, "The value provided is not in a valid format for type '{typeName}'.");
      AddTranslation(ParameterInvalidValueFormatError, LanguageOptions.Spanish, "El valor informado no tiene un formato válido para el tipo '{typeName}'.");
      AddTranslation(ParameterInvalidValueFormatError, LanguageOptions.PortugueseBrazil, "O valor informado não está em um formato válido para o tipo '{typeName}'.");

      AddTranslation(ParameterInvalidKeyFormatError, LanguageOptions.English, "Invalid Parameter Key format. The key must follow the pattern 'Module.Group.Name', where each segment contains at least 2 alphanumeric characters.");
      AddTranslation(ParameterInvalidKeyFormatError, LanguageOptions.Spanish, "Formato de clave de parámetro inválido. La clave debe seguir el patrón 'Module.Group.Name', donde cada segmento contiene al menos 2 caracteres alfanuméricos.");
      AddTranslation(ParameterInvalidKeyFormatError, LanguageOptions.PortugueseBrazil, "Formato de chave de parâmetro inválido. A chave deve seguir o padrão 'Module.Group.Name', onde cada segmento contém pelo menos 2 caracteres alfanuméricos.");
   }

   private void AddVariableTranslations()
   {
      AddVariableTranslation(SharedConst.Message.Variable.Number, LanguageOptions.English, "Number");
      AddVariableTranslation(SharedConst.Message.Variable.Number, LanguageOptions.Spanish, "Número");
      AddVariableTranslation(SharedConst.Message.Variable.Number, LanguageOptions.PortugueseBrazil, "Número");

      AddVariableTranslation(SharedConst.Message.Variable.Parameter, LanguageOptions.English, "Parameter");
      AddVariableTranslation(SharedConst.Message.Variable.Parameter, LanguageOptions.Spanish, "Parámetro");
      AddVariableTranslation(SharedConst.Message.Variable.Parameter, LanguageOptions.PortugueseBrazil, "Parâmetro");
   }
}
