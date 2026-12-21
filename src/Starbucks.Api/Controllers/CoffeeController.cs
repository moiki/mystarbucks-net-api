using Core.MediatOR.Contracts;
using Microsoft.AspNetCore.Mvc;
using Starbucks.Application.Coffees.Commands;
using Starbucks.Application.Coffees.Queries;
using Starbucks.Application.Dtos;

namespace Starbucks.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CoffeeController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// Gets all active coffees.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The list of coffees.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(List<CoffeeDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CoffeeDto>>> GetAll(CancellationToken ct)
    {
        var coffees = await _mediator.Send(new CoffeeGet.Query(), ct);
        return Ok(coffees);
    }

    /// <summary>
    /// Gets a coffee by its identifier.
    /// </summary>
    /// <param name="id">The coffee identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The requested coffee.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CoffeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CoffeeDto>> GetById(Guid id, CancellationToken ct)
    {
        var coffee = await _mediator.Send(new CoffeeGetById.Query { Id = id }, ct);
        if (coffee is null)
        {
            return NotFound();
        }

        return Ok(coffee);
    }

    /// <summary>
    /// Creates a new coffee.
    /// </summary>
    /// <param name="request">The coffee creation request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The created coffee.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(CoffeeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CoffeeDto>> Create([FromBody] CreateCoffeeRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new CoffeeCreate.Command
        {
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            Image = request.Image,
            CategoryId = request.CategoryId
        }, ct);

        if (result.Status == CoffeeCreate.CreateStatus.CategoryNotFound)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Category not found",
                Detail = "The specified category does not exist.",
                Instance = HttpContext.Request.Path
            });
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Coffee!.Id }, result.Coffee);
    }

    /// <summary>
    /// Updates an existing coffee.
    /// </summary>
    /// <param name="id">The coffee identifier.</param>
    /// <param name="request">The coffee update request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated coffee.</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CoffeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CoffeeDto>> Update(Guid id, [FromBody] UpdateCoffeeRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new CoffeeUpdate.Command
        {
            Id = id,
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            Image = request.Image,
            CategoryId = request.CategoryId
        }, ct);

        if (result.Status == CoffeeUpdate.UpdateStatus.CoffeeNotFound)
        {
            return NotFound();
        }

        if (result.Status == CoffeeUpdate.UpdateStatus.CategoryNotFound)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Category not found",
                Detail = "The specified category does not exist.",
                Instance = HttpContext.Request.Path
            });
        }

        return Ok(result.Coffee);
    }

    /// <summary>
    /// Soft-deletes a coffee.
    /// </summary>
    /// <param name="id">The coffee identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>No content when the coffee is deleted.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _mediator.Send(new CoffeeDelete.Command { Id = id }, ct);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Gets the active ingredients for a coffee.
    /// </summary>
    /// <param name="id">The coffee identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The list of ingredients related to the coffee.</returns>
    [HttpGet("{id:guid}/ingredients")]
    [ProducesResponseType(typeof(List<IngredientDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<IngredientDto>>> GetIngredients(Guid id, CancellationToken ct)
    {
        var ingredients = await _mediator.Send(new CoffeeIngredientsGet.Query { CoffeeId = id }, ct);
        if (ingredients is null)
        {
            return NotFound();
        }

        return Ok(ingredients);
    }

    /// <summary>
    /// Relates an ingredient to a coffee.
    /// </summary>
    /// <param name="id">The coffee identifier.</param>
    /// <param name="request">The ingredient relation request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The created relation.</returns>
    [HttpPost("{id:guid}/ingredients")]
    [ProducesResponseType(typeof(CoffeeIngredientDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CoffeeIngredientDto>> AddIngredient(Guid id, [FromBody] AddCoffeeIngredientRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new CoffeeIngredientAdd.Command
        {
            CoffeeId = id,
            IngredientId = request.IngredientId
        }, ct);

        if (result.Status == CoffeeIngredientAdd.AddStatus.CoffeeNotFound)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Coffee not found",
                Detail = "The specified coffee does not exist.",
                Instance = HttpContext.Request.Path
            });
        }

        if (result.Status == CoffeeIngredientAdd.AddStatus.IngredientNotFound)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Ingredient not found",
                Detail = "The specified ingredient does not exist.",
                Instance = HttpContext.Request.Path
            });
        }

        if (result.Status == CoffeeIngredientAdd.AddStatus.AlreadyExists)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Ingredient already related",
                Detail = "The ingredient is already related to this coffee.",
                Instance = HttpContext.Request.Path
            });
        }

        return CreatedAtAction(nameof(GetIngredients), new { id }, result.Link);
    }

    /// <summary>
    /// Removes an ingredient relation from a coffee.
    /// </summary>
    /// <param name="id">The coffee identifier.</param>
    /// <param name="ingredientId">The ingredient identifier.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>No content when the relation is removed.</returns>
    [HttpDelete("{id:guid}/ingredients/{ingredientId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveIngredient(Guid id, Guid ingredientId, CancellationToken ct)
    {
        var result = await _mediator.Send(new CoffeeIngredientRemove.Command
        {
            CoffeeId = id,
            IngredientId = ingredientId
        }, ct);

        if (result is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Coffee not found",
                Detail = "The specified coffee does not exist.",
                Instance = HttpContext.Request.Path
            });
        }

        if (!result.Value)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Ingredient relation not found",
                Detail = "The specified ingredient is not related to this coffee.",
                Instance = HttpContext.Request.Path
            });
        }

        return NoContent();
    }
}
