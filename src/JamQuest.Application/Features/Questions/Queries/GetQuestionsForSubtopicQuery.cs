namespace JamQuest.Application.Features.Questions.Queries;

public record GetQuestionsForSubtopicQuery(int SubtopicId) : IRequest<List<QuestionDto>>;

public class GetQuestionsForSubtopicQueryHandler : IRequestHandler<GetQuestionsForSubtopicQuery, List<QuestionDto>>
{
    private readonly IQuestionRepository _questionRepository;

    public GetQuestionsForSubtopicQueryHandler(IQuestionRepository questionRepository)
    {
        _questionRepository = questionRepository;
    }

    public async Task<List<QuestionDto>> Handle(GetQuestionsForSubtopicQuery query, CancellationToken ct)
    {
        var questions = await _questionRepository.GetBySubtopicIdAsync(query.SubtopicId, ct);
        return questions.Select(q => new QuestionDto(
            q.Id,
            q.QuestionText,
            null, // Explanation can reveal the answer; it is returned only after submission.
            q.ImageUrl,
            q.Difficulty,
            q.Year,
            q.ExamReference,
            q.HasDiagram,
            q.DiagramDescription,
            q.Options.Select(o => new QuestionOptionDto(o.Id, o.OptionLetter, o.OptionText)).ToList()
        )).ToList();
    }
}
