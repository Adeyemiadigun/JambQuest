namespace JamQuest.Application.Features.QuestionBank.Commands;

public record ImportQuestionBankCommand(QuestionBankImportDto BankDto) : IRequest<int>;

public class ImportQuestionBankCommandHandler : IRequestHandler<ImportQuestionBankCommand, int>
{
    private readonly ISubjectRepository _subjectRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ImportQuestionBankCommandHandler(
        ISubjectRepository subjectRepository,
        IQuestionRepository questionRepository,
        IUnitOfWork unitOfWork)
    {
        _subjectRepository = subjectRepository;
        _questionRepository = questionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(ImportQuestionBankCommand command, CancellationToken ct)
    {
        if (command.BankDto is null)
            throw new BusinessRuleViolationException("EmptyQuestionBank", "The question bank contains no chapters.");

        var chapters = (command.BankDto.Chapters ?? []).ToList();
        if (command.BankDto.BonusSection is not null)
        {
            var nextChapterNumber = chapters.Select(chapter => chapter.Chapter).DefaultIfEmpty(0).Max() + 1;
            chapters.Add(command.BankDto.BonusSection with { Chapter = nextChapterNumber });
        }

        if (chapters.Count == 0)
            throw new BusinessRuleViolationException("EmptyQuestionBank", "The question bank contains no chapters.");

        var subjectCode = ResolveSubjectCode(command.BankDto.Book);

        return await _unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var subject = await _subjectRepository.GetByCodeAsync(subjectCode, token);

            if (subject is null)
            {
                var nextSubjectOrder = await _subjectRepository.GetNextOrderIndexAsync(token);
                subject = new Subject(ResolveSubjectName(subjectCode), subjectCode, nextSubjectOrder);
                await _subjectRepository.AddAsync(subject, token);
            }

            int importedCount = 0;

            foreach (var chapterDto in chapters)
            {
                if (string.IsNullOrWhiteSpace(chapterDto.Title))
                    throw new BusinessRuleViolationException("InvalidChapter", $"Chapter {chapterDto.Chapter} is missing a title.");

                var topicName = chapterDto.Title.Trim();
                var topic = subject.Topics.FirstOrDefault(t => t.Name.Equals(topicName, StringComparison.OrdinalIgnoreCase));
                if (topic is null)
                {
                    var nextTopicOrder = subject.Topics.Select(t => t.OrderIndex).DefaultIfEmpty(0).Max() + 1;
                    topic = new Topic(subject.Id, topicName, nextTopicOrder);
                    subject.Topics.Add(topic);
                }

                var subtopicName = topicName;
                var subtopic = topic.Subtopics.FirstOrDefault(st => st.Name.Equals(subtopicName, StringComparison.OrdinalIgnoreCase));
                var subtopicIsNew = subtopic is null;
                if (subtopic is null)
                {
                    var nextSubtopicOrder = topic.Subtopics.Select(st => st.OrderIndex).DefaultIfEmpty(0).Max() + 1;
                    subtopic = new Subtopic(topic.Id, subtopicName, nextSubtopicOrder);
                    topic.Subtopics.Add(subtopic);
                }

                var existingQuestions = subtopicIsNew
                    ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    : (await _questionRepository.GetIdentitiesBySubtopicIdAsync(subtopic.Id, token))
                        .Select(q => BuildQuestionIdentity(q.ExamReference, q.QuestionText))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var qDto in chapterDto.Questions ?? [])
                {
                    if (string.IsNullOrWhiteSpace(qDto.Question))
                        throw new BusinessRuleViolationException("InvalidQuestion", $"Chapter '{topicName}' question #{qDto.QuestionNumber} has empty text.");

                    var questionText = qDto.Question.Trim();
                    var examReference = qDto.ExamReference?.Trim() ?? string.Empty;
                    var questionIdentity = BuildQuestionIdentity(examReference, questionText);
                    if (existingQuestions.Contains(questionIdentity)) continue;

                    if (qDto.Options is null || qDto.Options.Count < 2)
                        throw new BusinessRuleViolationException("InvalidOptions", $"Chapter '{topicName}' question #{qDto.QuestionNumber} must have at least two options.");

                    var normalizedCorrectAnswer = qDto.CorrectAnswer?.Trim().ToUpperInvariant() ?? string.Empty;

                    try
                    {
                        var options = qDto.Options
                            .Select(kvp => new QuestionOption(
                                kvp.Key,
                                kvp.Value,
                                kvp.Key.Trim().Equals(normalizedCorrectAnswer, StringComparison.OrdinalIgnoreCase)))
                            .ToList();

                        var question = new Question(
                            subtopic.Id,
                            questionText,
                            qDto.Explanation,
                            qDto.ImageUrl,
                            QuestionDifficulty.Medium,
                            ExtractYear(examReference),
                            command.BankDto.Book,
                            examReference,
                            qDto.HasDiagram,
                            qDto.DiagramDescription,
                            options);

                        subtopic.Questions.Add(question);
                        existingQuestions.Add(questionIdentity);
                        importedCount++;
                    }
                    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                    {
                        throw new BusinessRuleViolationException(
                            "InvalidQuestionData",
                            $"Chapter '{topicName}' question #{qDto.QuestionNumber}: {ex.Message}");
                    }
                }
            }

            await _unitOfWork.SaveChangesAsync(token);
            return importedCount;
        }, ct);
    }

    private static string ResolveSubjectCode(string? book)
    {
        var value = book ?? string.Empty;
        if (value.Contains("Physics", StringComparison.OrdinalIgnoreCase)) return "PHY";
        if (value.Contains("Chemistry", StringComparison.OrdinalIgnoreCase)) return "CHM";
        if (value.Contains("Biology", StringComparison.OrdinalIgnoreCase)) return "BIO";
        if (value.Contains("English", StringComparison.OrdinalIgnoreCase)) return "ENG";
        if (value.Contains("Mathematics", StringComparison.OrdinalIgnoreCase) || value.Contains("Maths", StringComparison.OrdinalIgnoreCase)) return "MTH";

        throw new BusinessRuleViolationException("UnknownSubject", "Could not determine the subject from the question bank book name.");
    }

    private static string ResolveSubjectName(string code) => code switch
    {
        "PHY" => "Physics",
        "CHM" => "Chemistry",
        "BIO" => "Biology",
        "ENG" => "English Language",
        "MTH" => "Mathematics",
        _ => code
    };

    private static int? ExtractYear(string? examReference)
    {
        if (string.IsNullOrWhiteSpace(examReference)) return null;
        var yearPart = examReference.Split(':')[0].Trim();
        var leadingDigits = new string(yearPart.TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(leadingDigits, out var year) ? year : null;
    }

    private static string BuildQuestionIdentity(string examReference, string questionText) =>
        $"{examReference.Trim()}\u001f{questionText.Trim()}";
}
