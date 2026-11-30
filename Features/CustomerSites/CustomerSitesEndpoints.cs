using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Mantenimiento de sedes y áreas de clientes tipo empresa (CustomerType.Company).
// No hay DELETE: las sedes y áreas se desactivan (IsActive = false) para preservar el histórico de guías.
public static class CustomerSitesEndpoints
{
    public static void MapCustomerSites(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customer-sites")
            .WithTags("CustomerSites")
            .RequirePermission(PermissionCodes.Customers);

        group.MapGet("/", async ([FromQuery] int customerId, RecepcionDbContext db) =>
        {
            var customerExists = await db.Customers.AnyAsync(x => x.Id == customerId);
            if (!customerExists)
            {
                return Results.NotFound("Cliente no encontrado.");
            }

            var sites = await db.CustomerSites
                .AsNoTracking()
                .Where(x => x.CustomerId == customerId)
                .OrderBy(x => x.Name)
                .Select(x => new CustomerSiteDto(
                    x.Id, x.Name, x.Address, x.IsActive,
                    x.Areas.OrderBy(a => a.Name).Select(a => new CustomerAreaDto(a.Id, a.Name, a.IsActive)).ToList()))
                .ToListAsync();

            return Results.Ok(new ApiResponse<List<CustomerSiteDto>>
            {
                Success = true,
                Message = "Sedes obtenidas correctamente.",
                StatusCode = StatusCodes.Status200OK,
                Data = sites
            });
        })
        .WithName("GetCustomerSites")
        .Produces<ApiResponse<List<CustomerSiteDto>>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .RequireAuthorization();

        group.MapPost("/", async (
            CreateCustomerSiteRequest request,
            IValidator<CreateCustomerSiteRequest> validator,
            RecepcionDbContext db) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
            }

            var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.CustomerId);
            if (customer is null)
            {
                return Results.BadRequest(new[] { "Cliente no encontrado." });
            }

            if (customer.CustomerType != CustomerType.Company)
            {
                return Results.BadRequest(new[] { "Solo los clientes tipo empresa pueden tener sedes." });
            }

            var name = request.Name.Trim();
            var nameLower = name.ToLower();
            var duplicated = await db.CustomerSites.AnyAsync(x => x.CustomerId == request.CustomerId && x.Name.ToLower() == nameLower);
            if (duplicated)
            {
                return Results.BadRequest(new[] { $"El cliente ya tiene una sede con el nombre '{name}'." });
            }

            var site = new CustomerSite
            {
                CustomerId = request.CustomerId,
                Name = name,
                Address = NormalizeOptional(request.Address),
                IsActive = true,
                CreatedAt = Now()
            };

            await db.CustomerSites.AddAsync(site);
            await db.SaveChangesAsync();

            var response = new ApiResponse<CustomerSiteDto>
            {
                Success = true,
                Message = "Sede registrada correctamente.",
                StatusCode = StatusCodes.Status201Created,
                Data = ToDto(site)
            };

            return Results.Created($"/api/customer-sites/{site.Id}", response);
        })
        .WithName("CreateCustomerSite")
        .Produces<ApiResponse<CustomerSiteDto>>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .RequireAuthorization();

        group.MapPut("/{id:long}", async (
            long id,
            UpdateCustomerSiteRequest request,
            IValidator<UpdateCustomerSiteRequest> validator,
            RecepcionDbContext db) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
            }

            var site = await db.CustomerSites
                .Include(x => x.Areas)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (site is null)
            {
                return Results.NotFound("Sede no encontrada.");
            }

            var name = request.Name.Trim();
            var nameLower = name.ToLower();
            var duplicated = await db.CustomerSites.AnyAsync(x => x.CustomerId == site.CustomerId && x.Id != id && x.Name.ToLower() == nameLower);
            if (duplicated)
            {
                return Results.BadRequest(new[] { $"El cliente ya tiene una sede con el nombre '{name}'." });
            }

            site.Name = name;
            site.Address = NormalizeOptional(request.Address);
            site.IsActive = request.IsActive;
            site.UpdatedAt = Now();

            await db.SaveChangesAsync();

            return Results.Ok(new ApiResponse<CustomerSiteDto>
            {
                Success = true,
                Message = "Sede actualizada correctamente.",
                StatusCode = StatusCodes.Status200OK,
                Data = ToDto(site)
            });
        })
        .WithName("UpdateCustomerSite")
        .Produces<ApiResponse<CustomerSiteDto>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .RequireAuthorization();

        group.MapPost("/{siteId:long}/areas", async (
            long siteId,
            CreateCustomerAreaRequest request,
            IValidator<CreateCustomerAreaRequest> validator,
            RecepcionDbContext db) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
            }

            var siteExists = await db.CustomerSites.AnyAsync(x => x.Id == siteId);
            if (!siteExists)
            {
                return Results.NotFound("Sede no encontrada.");
            }

            var name = request.Name.Trim();
            var nameLower = name.ToLower();
            var duplicated = await db.CustomerAreas.AnyAsync(x => x.CustomerSiteId == siteId && x.Name.ToLower() == nameLower);
            if (duplicated)
            {
                return Results.BadRequest(new[] { $"La sede ya tiene un área con el nombre '{name}'." });
            }

            var area = new CustomerArea
            {
                CustomerSiteId = siteId,
                Name = name,
                IsActive = true,
                CreatedAt = Now()
            };

            await db.CustomerAreas.AddAsync(area);
            await db.SaveChangesAsync();

            var response = new ApiResponse<CustomerAreaDto>
            {
                Success = true,
                Message = "Área registrada correctamente.",
                StatusCode = StatusCodes.Status201Created,
                Data = ToAreaDto(area)
            };

            return Results.Created($"/api/customer-sites/areas/{area.Id}", response);
        })
        .WithName("CreateCustomerArea")
        .Produces<ApiResponse<CustomerAreaDto>>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .RequireAuthorization();

        group.MapPut("/areas/{areaId:long}", async (
            long areaId,
            UpdateCustomerAreaRequest request,
            IValidator<UpdateCustomerAreaRequest> validator,
            RecepcionDbContext db) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                return Results.BadRequest(validation.Errors.Select(e => e.ErrorMessage));
            }

            var area = await db.CustomerAreas.FirstOrDefaultAsync(x => x.Id == areaId);
            if (area is null)
            {
                return Results.NotFound("Área no encontrada.");
            }

            var name = request.Name.Trim();
            var nameLower = name.ToLower();
            var duplicated = await db.CustomerAreas.AnyAsync(x => x.CustomerSiteId == area.CustomerSiteId && x.Id != areaId && x.Name.ToLower() == nameLower);
            if (duplicated)
            {
                return Results.BadRequest(new[] { $"La sede ya tiene un área con el nombre '{name}'." });
            }

            area.Name = name;
            area.IsActive = request.IsActive;
            area.UpdatedAt = Now();

            await db.SaveChangesAsync();

            return Results.Ok(new ApiResponse<CustomerAreaDto>
            {
                Success = true,
                Message = "Área actualizada correctamente.",
                StatusCode = StatusCodes.Status200OK,
                Data = ToAreaDto(area)
            });
        })
        .WithName("UpdateCustomerArea")
        .Produces<ApiResponse<CustomerAreaDto>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .RequireAuthorization();
    }

    private static DateTime Now() =>
        TimeZoneInfo.ConvertTime(DateTime.Now, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CustomerAreaDto ToAreaDto(CustomerArea area) => new(area.Id, area.Name, area.IsActive);

    private static CustomerSiteDto ToDto(CustomerSite site) => new(
        site.Id, site.Name, site.Address, site.IsActive,
        site.Areas.OrderBy(a => a.Name).Select(ToAreaDto).ToList());
}
