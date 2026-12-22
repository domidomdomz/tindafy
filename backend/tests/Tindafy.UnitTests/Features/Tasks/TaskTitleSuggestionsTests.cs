using Tindafy.Api.Features.Tasks;

namespace Tindafy.UnitTests.Features.Tasks;

public class TaskTitleSuggestionsTests
{
    private static readonly string[] MedicalFragments =
    [
        "diagnos",
        "prescri",
        "dosage",
        "medication",
        "symptom",
        "treat",
        "clinic",
        "doctor",
        "pharmacy advice",
        "medical advice",
    ];

    [Fact]
    public void Suggestions_include_spec_examples()
    {
        Assert.Contains(TaskTitleSuggestions.CourtesyFollowUp, TaskTitleSuggestions.All);
        Assert.Contains(TaskTitleSuggestions.RestockCheck, TaskTitleSuggestions.All);
    }

    [Fact]
    public void Suggestions_do_not_imply_medical_advice()
    {
        foreach (var title in TaskTitleSuggestions.All)
        {
            var lower = title.ToLowerInvariant();
            foreach (var fragment in MedicalFragments)
            {
                Assert.DoesNotContain(fragment, lower);
            }
        }
    }
}
