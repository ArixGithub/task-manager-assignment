using Microsoft.AspNetCore.Mvc;
using TaskManager.API.Models.DTOs;
using TaskManager.API.Services;

namespace TaskManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TagsController : ControllerBase
{
    private readonly ITagService _tagService;

    public TagsController(ITagService tagService) => _tagService = tagService;

    [HttpGet]
    public async Task<ActionResult<List<TagResponse>>> GetTags()
    {
        return Ok(await _tagService.GetTagsAsync());
    }
}
