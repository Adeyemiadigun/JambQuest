namespace JamQuest.Application.Features.QuestionBank.Commands;

public record ImportQuestionBankCommand(QuestionBankImportDto BankDto) : IRequest<int>;

public class ImportQuestionBankCommandHandler : IRequestHandler<ImportQuestionBankCommand, int>
{
    private readonly ISubjectRepository _subjectRepository;
    private readonly IQuestionRepository _questionRepository;

    public ImportQuestionBankCommandHandler(ISubjectRepository subjectRepository, IQuestionRepository questionRepository)
    {
        _subjectRepository = subjectRepository;
        _questionRepository = questionRepository;
    }

    public async Task<int> Handle(ImportQuestionBankCommand command, CancellationToken ct)
    {
        if (command.BankDto.Chapters is null || command.BankDto.Chapters.Count == 0)
            throw new BusinessRuleViolationException("EmptyQuestionBank", "The question bank contains no chapters.");

        var subjectCode = ResolveSubjectCode(command.BankDto.Book);
        var subject = await _subjectRepository.GetByCodeAsync(subjectCode, ct);

        if (subject is null)
        {
            subject = new Subject(ResolveSubjectName(subjectCode), subjectCode, 1);
            await _subjectRepository.AddAsync(subject, ct);
            await _subjectRepository.SaveChangesAsync(ct);
        }

        int importedCount = 0;

        foreach (var chapterDto in command.BankDto.Chapters)
        {
            var topicName = chapterDto.Title.Trim();
            var topic = subject.Topics.FirstOrDefault(t => t.Name.Equals(topicName, StringComparison.OrdinalIgnoreCase));
            if (topic is null)
            {
                topic = new Topic(subject.Id, topicName, subject.Topics.Count + 1);
                subject.Topics.Add(topic);
                await _subjectRepository.SaveChangesAsync(ct);
            }

            var subtopicName = topicName;
            var subtopic = topic.Subtopics.FirstOrDefault(st => st.Name.Equals(subtopicName, StringComparison.OrdinalIgnoreCase));
            if (subtopic is null)
            {
                subtopic = new Subtopic(topic.Id, subtopicName, topic.Subtopics.Count + 1);
                topic.Subtopics.Add(subtopic);
                await _subjectRepository.SaveChangesAsync(ct);
            }

            var existingQuestions = await _questionRepository.GetBySubtopicIdAsync(subtopic.Id, ct);
            var existingTexts = existingQuestions.Select(q => q.QuestionText).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var newQuestions = new List<Question>();
            foreach (var qDto in chapterDto.Questions)
            {
                var questionText = qDto.Question.Trim();
                if (existingTexts.Contains(questionText)) continue;

                var options = qDto.Options
                    .Select(kvp => new QuestionOption(kvp.Key, kvp.Value, kvp.Key == qDto.CorrectAnswer))
                    .ToList();

                var question = new Question(
                    subtopic.Id,
                    questionText,
                    qDto.Explanation,
                    null,
                    "medium",
                    ExtractYear(qDto.ExamReference),
                    command.BankDto.Book,
                    qDto.ExamReference,
                    qDto.HasDiagram,
                    qDto.DiagramDescription,
                    options
                );

                newQuestions.Add(question);
                existingTexts.Add(questionText);
            }

            if (newQuestions.Count > 0)
            {
                await _questionRepository.AddRangeAsync(newQuestions, ct);
                await _questionRepository.SaveChangesAsync(ct);
                importedCount += newQuestions.Count;
            }
        }

        return importedCount;
    }

    private static string ResolveSubjectCode(string? book)
    {
        var value = book ?? string.Empty;
        if (value.Contains("Physics", StringComparison.OrdinalIgnoreCase)) return "PHY";
        if (value.Contains("Chemistry", StringComparison.OrdinalIgnoreCase)) return "CHM";
        if (value.Contains("Biology", StringComparison.OrdinalIgnoreCase)) return "BIO";
        if (value.Contains("English", StringComparison.OrdinalIgnoreCase)) return "ENG";

        throw new BusinessRuleViolationException("UnknownSubject", "Could not determine the subject from the question bank book name.");
    }

    private static string ResolveSubjectName(string code) => code switch
    {
        "PHY" => "Physics",
        "CHM" => "Chemistry",
        "BIO" => "Biology",
        "ENG" => "English Language",
        _ => code
    };

    private static int? ExtractYear(string? examReference)
    {
        if (string.IsNullOrWhiteSpace(examReference)) return null;
        var yearPart = examReference.Split(':')[0].Trim();
        return int.TryParse(yearPart, out var year) ? year : null;
    }
}
