using Core.Mappy.Interfaces;
using Core.MediatOR.Contracts;
using Microsoft.AspNetCore.Mvc;
using Starbucks.Application.Categories.Commands;
using Starbucks.Application.Categories.Queries;
using Starbucks.Application.Dtos;
using Starbucks.Domain;

namespace Starbucks.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CategoryController(IMediator mediator, IMapper mapper) : ControllerBase
{
    private readonly IMediator _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    /// <summary>
    /// Gets all active categories.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The list of categories.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct)
    {
        var categories = await _mediator.Send(new CategoryGet.Query(), ct);
        var response = _mapper.Map<List<Category>, List<CategoryDto>>(categories);
        return Ok(response);
    }

    /// <summary>
    /// Gets a category by its identifier.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The requested category.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> GetById(Guid id, CancellationToken ct)
    {
        var category = await _mediator.Send(new CategoryGetById.Query { Id = id }, ct);
        if (category is null)
        {
            return NotFound();
        }

        var response = _mapper.Map<Category, CategoryDto>(category);
        return Ok(response);
    }

    /// <summary>
    /// Creates a new category.
    /// </summary>
    /// <param name="request">The category creation request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The created category.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        var category = await _mediator.Send(new CategoryCreate.Command
        {
            Name = request.Name,
            Description = request.Description
        }, ct);

        var response = _mapper.Map<Category, CategoryDto>(category);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>
    /// Updates an existing category.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="request">The category update request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated category.</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> Update(Guid id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        var category = await _mediator.Send(new CategoryUpdate.Command
        {
            Id = id,
            Name = request.Name,
            Description = request.Description
        }, ct);

        if (category is null)
        {
            return NotFound();
        }

        var response = _mapper.Map<Category, CategoryDto>(category);
        return Ok(response);
    }

    /// <summary>
    /// Soft-deletes a category.
    /// </summary>
    /// <param name="id">The category identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>No content when the category is deleted.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _mediator.Send(new CategoryDelete.Command { Id = id }, ct);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
