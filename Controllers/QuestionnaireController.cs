using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace SupportRoadmap;

[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api")]
public sealed class QuestionnaireController : ControllerBase
{
    private readonly QuestionnaireValidator validator;
    private readonly InMemoryQuestionnaireRepository questionnaires;
    private readonly RoadmapService roadmapService;
    private readonly IAntiforgery antiforgery;

    public QuestionnaireController(
        QuestionnaireValidator validator,
        InMemoryQuestionnaireRepository questionnaires,
        RoadmapService roadmapService,
        IAntiforgery antiforgery)
    {
        this.validator = validator;
        this.questionnaires = questionnaires;
        this.roadmapService = roadmapService;
        this.antiforgery = antiforgery;
    }

    [HttpGet("options")]
    public IActionResult Options() => Ok(new
    {
        requestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken,
        measures = SupportMeasure.All
    });

    [HttpGet("questionnaire")]
    public IActionResult GetQuestionnaire()
    {
        var questionnaire = questionnaires.GetQuestionnaireData(HttpContext.Session);

        return Ok(questionnaire is null ? new QuestionnaireForm() : QuestionnaireForm.From(questionnaire));
    }

    [HttpPost("questionnaire")]
    public async Task<IActionResult> Save([FromForm] QuestionnaireForm form)
    {
        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return BadRequest();
        }

        var result = validator.ValidateAllFields(form);
        if (result.Questionnaire is null)
        {
            return UnprocessableEntity(result.Errors);
        }

        questionnaires.SaveQuestionnaire(HttpContext.Session, result.Questionnaire);

        return NoContent();
    }

    [HttpGet("roadmap")]
    public IActionResult ViewRoadmap()
    {
        var questionnaire = questionnaires.GetQuestionnaireData(HttpContext.Session);
        if (questionnaire is null)
        {
            return NotFound();
        }

        var roadmap = roadmapService.GenerateRoadmap(questionnaire);
        
        return Ok(roadmap);
    }
}
