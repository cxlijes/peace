namespace SupportRoadmap;

public enum DeadlineRule { FifteenWorkingDays, OneYear }

public sealed record RoadmapRule(
    string Name, string? Agency, string Action, IReadOnlyList<string> Documents,
    DeadlineRule? DeadlineRule = null, string? DeadlineDescription = null);

public sealed record RoadmapStep(RoadmapRule Rule, DateOnly? Deadline);
public sealed record Roadmap(Questionnaire Questionnaire, IReadOnlyList<RoadmapStep> Steps);

public sealed class RoadmapRuleRepository
{
    private static readonly IReadOnlyList<(Predicate<Questionnaire> AppliesTo, IReadOnlyList<RoadmapRule> Steps)> Rules =
    [
        (
            questionnaire => questionnaire.IsParticipantOrFamilyMember
                && questionnaire.SupportMeasure.Code == SupportMeasure.StateSupport.Code,
            [
                new("Записаться на прием", "Управление по вопросам миграции МВД России",
                    "Предварительно запишитесь на прием", []),
                new("Обратиться в управление", "Управление по вопросам миграции МВД России",
                    "Обратитесь в управление за мерами господдержки", [],
                    DeadlineRule.FifteenWorkingDays, "В течение 15 рабочих дней с даты въезда в РФ")
            ]),
        (
            questionnaire => questionnaire.IsParticipantOrFamilyMember
                && questionnaire.SupportMeasure.Code == SupportMeasure.RelocationCompensation.Code,
            [
                new("Подготовить документы об оплате", null,
                    "Соберите подтверждения оплаты по вашим расходам на переселение",
                    ["Документы об оплате проезда, перевозки имущества или иных расходов на переселение"]),
                new("Подать заявление на компенсацию", null,
                    "Подайте заявление на компенсацию расходов на переселение", [],
                    DeadlineRule.OneYear, "В течение одного года с даты въезда в РФ")
            ])
    ];

    internal IEnumerable<RoadmapRule> GetApplicableSteps(Questionnaire questionnaire)
    {
        foreach (var rule in Rules)
        {
            if (!rule.AppliesTo(questionnaire))
            {
                continue;
            }

            foreach (var step in rule.Steps)
            {
                yield return step;
            }
        }
    }
}

public sealed class RoadmapService
{
    private readonly RoadmapRuleRepository rules;

    public RoadmapService(RoadmapRuleRepository rules)
    {
        this.rules = rules;
    }

    public Roadmap GenerateRoadmap(Questionnaire questionnaire)
    {
        var steps = new List<RoadmapStep>();

        foreach (var rule in rules.GetApplicableSteps(questionnaire))
        {
            var deadline = CalculateDeadline(questionnaire.EntryDate, rule.DeadlineRule);
            steps.Add(new RoadmapStep(rule, deadline));
        }

        return new Roadmap(questionnaire, steps);
    }

    private static DateOnly? CalculateDeadline(DateOnly entryDate, DeadlineRule? rule) => rule switch
    {
        null => null,
        DeadlineRule.FifteenWorkingDays => AddWorkingDays(entryDate, 15),
        DeadlineRule.OneYear => entryDate.AddYears(1),
        _ => throw new ArgumentOutOfRangeException(nameof(rule))
    };

    private static DateOnly AddWorkingDays(DateOnly date, int remaining)
    {
        while (remaining > 0)
        {
            date = date.AddDays(1);
            if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                remaining--;
            }
        }

        return date;
    }
}
