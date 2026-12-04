using System.Globalization;
using System.Text.Json;

namespace SupportRoadmap;

public sealed record SupportMeasure(string Code, string Name)
{
    public static SupportMeasure StateSupport { get; } =
        new("state-support", "Меры государственной поддержки");

    public static SupportMeasure RelocationCompensation { get; } =
        new("relocation-compensation", "Компенсация расходов на переселение");

    public static IReadOnlyList<SupportMeasure> All { get; } = [StateSupport, RelocationCompensation];
}

public sealed record Questionnaire(
    string FullName, string Citizenship, DateOnly EntryDate,
    bool IsParticipantOrFamilyMember, SupportMeasure SupportMeasure);

public sealed class QuestionnaireForm
{
    public string? FullName { get; set; }
    public string? Citizenship { get; set; }
    public string? EntryDate { get; set; }
    public bool IsParticipantOrFamilyMember { get; set; }
    public string? MeasureCode { get; set; }

    public static QuestionnaireForm From(Questionnaire questionnaire) => new()
    {
        FullName = questionnaire.FullName,
        Citizenship = questionnaire.Citizenship,
        EntryDate = questionnaire.EntryDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IsParticipantOrFamilyMember = questionnaire.IsParticipantOrFamilyMember,
        MeasureCode = questionnaire.SupportMeasure.Code
    };
}

public sealed record QuestionnaireValidation(Questionnaire? Questionnaire, Dictionary<string, string> Errors);

public sealed class QuestionnaireValidator
{
    private readonly TimeProvider clock;

    public QuestionnaireValidator(TimeProvider clock)
    {
        this.clock = clock;
    }

    public QuestionnaireValidation ValidateAllFields(QuestionnaireForm form)
    {
        var errors = new Dictionary<string, string>();
        var fullName = ValidateRequiredText(form.FullName, nameof(form.FullName), "Укажите ФИО", errors);
        var citizenship = ValidateRequiredText(form.Citizenship, nameof(form.Citizenship), "Укажите гражданство", errors);
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        if (!DateOnly.TryParseExact(form.EntryDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var entryDate))
        {
            errors[nameof(form.EntryDate)] = "Укажите корректную дату въезда в РФ";
        }

        else if (entryDate > today)
        {
            errors[nameof(form.EntryDate)] = "Дата въезда не может быть в будущем";
        }

        if (!form.IsParticipantOrFamilyMember)
        {
            errors[nameof(form.IsParticipantOrFamilyMember)] = "Отметьте, что вы участник программы или член семьи участника";
        }

        var measure = SupportMeasure.All.SingleOrDefault(item => item.Code == form.MeasureCode);

        if (measure is null)
        {
            errors[nameof(form.MeasureCode)] = "Выберите меру государственной поддержки или компенсацию расходов на переселение";
        }

        if (errors.Count > 0)
        {
            return new(null, errors);
        }

        var questionnaire = new Questionnaire(fullName, citizenship, entryDate, form.IsParticipantOrFamilyMember, measure!);

        return new QuestionnaireValidation(questionnaire, errors);
    }

    private static string ValidateRequiredText(string? value, string field, string requiredMessage,
        Dictionary<string, string> errors)
    {
        var trimmed = value?.Trim() ?? "";
        
        if (trimmed.Length == 0)
        {
            errors[field] = requiredMessage;
        }

        return trimmed;
    }
}

public sealed class InMemoryQuestionnaireRepository
{
    private const string Key = "Questionnaire";

    public Questionnaire? GetQuestionnaireData(ISession session)
    {
        var data = session.GetString(Key);

        return data is null ? null : JsonSerializer.Deserialize<Questionnaire>(data);
    }

    public void SaveQuestionnaire(ISession session, Questionnaire questionnaire) =>
        session.SetString(Key, JsonSerializer.Serialize(questionnaire));
}
