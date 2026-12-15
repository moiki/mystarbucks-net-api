using Core.MediatOR.Contracts;
using Microsoft.AspNetCore.Mvc;
using Starbucks.Application.Dtos;
using static Starbucks.Application.Categories.Queries.CategoryGet;

namespace Starbucks.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CategoryController(IMediator _mediator): ControllerBase
{

    private readonly IMediator mediator = _mediator;
    [HttpGet]
    public async Task<List<CategoryDto>> get(CancellationToken ct)
    {
        var categoryQuery = new Query();
        return await mediator.Send(categoryQuery, ct);
    }
}
