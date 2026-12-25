using Courier.Domain;
using Courier.Domain.Messages;
using FluentAssertions;
using IAM.Domain;
using IAM.Domain.Messages;
using Shared.Domain;
using Shared.Domain.Messages;
using System.Reflection;

namespace Core.API.Tests;

public class TranslationRegistrationTests
{
   [Fact]
   public void MessageCodesAndEntityLabels_ShouldCoverEverySupportedLanguage()
   {
      CheckProvider(SharedTranslatedMessagesProvider.Instance, [SharedConst.Message.Variable.Parameter]);
      CheckProvider(IamTranslatedMessagesProvider.Instance,
         [IamConst.Message.Variable.Organization, IamConst.Message.Variable.Password, IamConst.Message.Variable.Permission,
          IamConst.Message.Variable.Role, IamConst.Message.Variable.User]);
      CheckProvider(CourierTranslatedMessagesProvider.Instance,
         [CourierConst.Message.Variable.Email, CourierConst.Message.Variable.Notification, CourierConst.Message.Variable.Template,
          CourierConst.Message.Variable.TemplateTranslation, CourierConst.Message.Variable.UserPreference]);
   }

   private static void CheckProvider(BaseTranslatedMessagesProvider provider, string[] entities)
   {
      var codes = provider.GetType().GetFields(BindingFlags.Public | BindingFlags.Static)
         .Where(field => field.IsLiteral && field.FieldType == typeof(string))
         .Select(field => (string)field.GetRawConstantValue()!).ToArray();
      codes.Should().NotBeEmpty();
      foreach (var code in codes)
      {
         // Regex validation returns the parameter owner's configured message verbatim.
         if (provider is SharedTranslatedMessagesProvider && code == SharedTranslatedMessagesProvider.ParameterInvalidValueError)
            continue;

         var messages = provider.GetTranslations(code);
         CheckTranslations(code, messages);
         provider.GetTranslation(code, "unsupported").Should().Be(messages[LanguageOptions.English]);
      }
      foreach (var entity in entities)
         CheckTranslations(entity, provider.GetVariableTranslations(entity));
   }

   private static void CheckTranslations(string key, Dictionary<string, string> translations)
   {
      foreach (var language in LanguageOptions.AllowedLanguages)
         translations.Should().ContainKey(language, $"'{key}' needs a translation").WhoseValue.Should().NotBeNullOrWhiteSpace();
   }
}
