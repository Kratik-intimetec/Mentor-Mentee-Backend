using MentorMenteePlatform.Application.DTOs;

namespace MentorMenteePlatform.Application.Common;

public static class QuizQuestionValidator
{
    public static bool IsValid(
        IReadOnlyList<GeneratedQuizQuestion> questions,
        int expectedCount,
        int optionsPerQuestion)
    {
        if (questions.Count != expectedCount)
        {
            return false;
        }

        var texts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var question in questions)
        {
            if (string.IsNullOrWhiteSpace(question.SkillName)
                || string.IsNullOrWhiteSpace(question.QuestionText)
                || string.IsNullOrWhiteSpace(question.CorrectOption)
                || question.Options.Count != optionsPerQuestion)
            {
                return false;
            }

            if (!texts.Add(question.QuestionText.Trim()))
            {
                return false;
            }

            var optionKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var option in question.Options)
            {
                if (string.IsNullOrWhiteSpace(option) || !optionKeys.Add(option.Trim()))
                {
                    return false;
                }
            }

            if (!question.Options.Any(o =>
                    string.Equals(o.Trim(), question.CorrectOption.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }
        }

        return true;
    }
}
