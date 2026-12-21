using Core.MediatOR.Contracts;
using Microsoft.AspNetCore.Mvc;
using Starbucks.Application.Dtos;
using Starbucks.Application.Ingredients.Commands;
using Starbucks.Application.Ingredients.Queries;

namespace Starbucks.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class IngredientController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Gets all active ingredients.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The list of ingredients.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<IngredientDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<IngredientDto>>> GetAll(CancellationToken ct)
    {
        var ingredients = await _mediator.Send(new IngredientGet.Query(), ct);
        return Ok(ingredients);
    }

    /// <summary>
    /// Gets an ingredient by its identifier.
    /// </summary>
    /// <param name="id">The ingredient identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The requested ingredient.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(IngredientDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IngredientDto>> GetById(Guid id, CancellationToken ct)
    {
        var ingredient = await _mediator.Send(new IngredientGetById.Query { Id = id }, ct);
        if (ingredient is null)
        {
            return NotFound();
        }

        return Ok(ingredient);
    }

    /// <summary>
    /// Creates a new ingredient.
    /// </summary>
    /// <param name="request">The ingredient creation request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The created ingredient.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(IngredientDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IngredientDto>> Create([FromBody] CreateIngredientRequest request, CancellationToken ct)
    {
        var ingredient = await _mediator.Send(new IngredientCreate.Command
        {
            Name = request.Name
        }, ct);

        return CreatedAtAction(nameof(GetById), new { id = ingredient.Id }, ingredient);
    }

    /// <summary>
    /// Updates an existing ingredient.
    /// </summary>
    /// <param name="id">The ingredient identifier.</param>
    /// <param name="request">The ingredient update request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated ingredient.</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(IngredientDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IngredientDto>> Update(Guid id, [FromBody] UpdateIngredientRequest request, CancellationToken ct)
    {
        var ingredient = await _mediator.Send(new IngredientUpdate.Command
        {
            Id = id,
            Name = request.Name
        }, ct);

        if (ingredient is null)
        {
            return NotFound();
        }

        return Ok(ingredient);
    }

    /// <summary>
    /// Soft-deletes an ingredient.
    /// </summary>
    /// <param name="id">The ingredient identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>No content when the ingredient is deleted.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _mediator.Send(new IngredientDelete.Command { Id = id }, ct);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
