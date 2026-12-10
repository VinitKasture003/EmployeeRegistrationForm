
using EmployeeRegistrationForm;
using EmployeeRegistrationForm.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EmployeeRegistrationForm.Dtos;
using System.Reflection.Metadata.Ecma335;

public class EmployeeController : Controller
{
    private readonly AppDbContext _context;

    public EmployeeController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> LookupPincode(string? pincode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pincode))
            return BadRequest(new { message = "PIN code is required." });

        var normalizedPin = pincode.Trim();

        if (normalizedPin.Length != 6 || !normalizedPin.All(char.IsDigit))
            return BadRequest(new { message = "Please enter a valid 6-digit PIN code." });

        using var client = new HttpClient();

        List<PostalApiResponse>? response;
        try
        {
            response = await client.GetFromJsonAsync<List<PostalApiResponse>>(
                $"https://api.postalpincode.in/pincode/{normalizedPin}",
                cancellationToken);
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { message = "Unable to reach the PIN code lookup service." });
        }

        var firstResult = response?.FirstOrDefault();
        if (firstResult is null)
        {
            return NotFound(new { message = "No location details found for this PIN code." });
        }

        var validOffices = firstResult?.PostOffice?
            .Where(po => !string.IsNullOrWhiteSpace(po.State) && !string.IsNullOrWhiteSpace(po.Country))
            .ToList() ?? [];

        if (firstResult?.Status == "Success" && validOffices.Count == 0)
            return NotFound(new { message = "No location details found for this PIN code." });

        var locations = validOffices
        .Select(po => new
        {
            City = po.District!.Trim(),
            State = po.State!.Trim(),
            Country = po.Country!.Trim()
        })
        .Distinct()
        .ToList();

        return Ok(locations);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View();
    }


    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? department)
    {
        var query = _context.Employees
            .Include(e => e.Experiences)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(e =>
                e.FullName.ToLower().Contains(term) ||
                e.Email.ToLower().Contains(term) ||
                e.City.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            query = query.Where(e => e.DepartmentName == department);
        }

        ViewBag.Search = search;
        ViewBag.SelectedDepartment = department;
        ViewBag.Departments = await _context.Departments
            .Where(d => d.isActive)
            .OrderBy(d => d.Name)
            .Select(d => d.Name)
            .ToListAsync();

        var employees = await query
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        return View(employees);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var employee = await _context.Employees
            .Include(e => e.Experiences)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null)
        {
            return NotFound();
        }

        employee.Experiences = employee.Experiences
            .OrderByDescending(x => x.StartDate)
            .ToList();

        return View(employee);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EmployeeModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        SanitizeEmployeeModel(model);

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            string normalizedEmail = model.Email.ToLower();
            bool emailExists = await _context.Employees
                .AnyAsync(e => e.Id != id && e.Email.ToLower() == normalizedEmail);

            if (emailExists)
            {
                ModelState.AddModelError(nameof(model.Email), "Another employee is already using this email.");
                return View();
            }
        }

        var submittedExperiences = FilterValidExperiences(model.Experiences);

        if (!ModelState.IsValid)
        {
            model.Experiences = submittedExperiences;
            return View(model);
        }

        var existingEmployee = await _context.Employees
            .Include(e => e.Experiences)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (existingEmployee == null)
        {
            return NotFound();
        }

        // 1. Update scalar employee fields
        existingEmployee.FullName = model.FullName;
        existingEmployee.Email = model.Email;
        existingEmployee.DepartmentName = model.DepartmentName;
        existingEmployee.Pincode = model.Pincode;
        existingEmployee.City = model.City;
        existingEmployee.State = model.State;
        existingEmployee.Country = model.Country;

        // 2. Remove experiences that were deleted on the UI
        var incomingIds = submittedExperiences
            .Where(x => x.Id > 0)
            .Select(x => x.Id)
            .ToHashSet();

        var toRemove = existingEmployee.Experiences
            .Where(x => !incomingIds.Contains(x.Id))
            .ToList();

        _context.EmployeeExperiences.RemoveRange(toRemove);

        // 3. Update existing experiences & insert newly added ones
        foreach (var exp in submittedExperiences)
        {
            if (exp.Id > 0)
            {
                var existingExp = existingEmployee.Experiences.FirstOrDefault(x => x.Id == exp.Id);
                if (existingExp != null)
                {
                    existingExp.CompanyName = exp.CompanyName;
                    existingExp.Designation = exp.Designation;
                    existingExp.StartDate = exp.StartDate;
                    existingExp.EndDate = exp.EndDate;
                    existingExp.JobDescription = exp.JobDescription;
                }
            }
            else
            {
                existingEmployee.Experiences.Add(new EmployeeExperienceModel
                {
                    EmployeeId = existingEmployee.Id,
                    CompanyName = exp.CompanyName,
                    Designation = exp.Designation,
                    StartDate = exp.StartDate,
                    EndDate = exp.EndDate,
                    JobDescription = exp.JobDescription
                });
            }
        }

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Employee updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var employee = await _context.Employees
            .Include(e => e.Experiences)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null)
        {
            TempData["ErrorMessage"] = "Employee not found.";
            return RedirectToAction(nameof(Index));
        }

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Deleted {employee.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    private static void SanitizeEmployeeModel(EmployeeModel model)
    {
        model.FullName = model.FullName?.Trim() ?? string.Empty;
        model.Email = model.Email?.Trim() ?? string.Empty;
        model.DepartmentName = model.DepartmentName?.Trim() ?? string.Empty;
        model.Pincode = model.Pincode?.Trim() ?? string.Empty;
        model.City = model.City?.Trim() ?? string.Empty;
        model.State = model.State?.Trim() ?? string.Empty;
        model.Country = model.Country?.Trim() ?? string.Empty;
    }

    private static List<EmployeeExperienceModel> FilterValidExperiences(IEnumerable<EmployeeExperienceModel>? experiences)
    {
        return (experiences ?? Enumerable.Empty<EmployeeExperienceModel>())
            .Where(e => !string.IsNullOrWhiteSpace(e.CompanyName)
                     && !string.IsNullOrWhiteSpace(e.Designation)
                     && e.StartDate != default)
            .Select(e => new EmployeeExperienceModel
            {
                Id = e.Id,
                EmployeeId = e.EmployeeId,
                CompanyName = e.CompanyName.Trim(),
                Designation = e.Designation.Trim(),
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                JobDescription = string.IsNullOrWhiteSpace(e.JobDescription) ? null : e.JobDescription.Trim()
            })
            .ToList();
    }


    [HttpPost]
    public async Task<IActionResult> Create(EmployeeModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            string normalizedEmail = model.Email.Trim().ToLower();

            bool emailExists = await _context.Employees
                .AnyAsync(e => e.Email.ToLower() == normalizedEmail);

            if (emailExists)
            {
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
                return View();
            }
        }

        var validExperiences = (model.Experiences ?? Enumerable.Empty<EmployeeExperienceModel>())
            .Where(e => !string.IsNullOrWhiteSpace(e.CompanyName)
                     && !string.IsNullOrWhiteSpace(e.Designation)
                     && e.StartDate != default)
            .Select(e => new EmployeeExperienceModel
            {
                CompanyName = e.CompanyName.Trim(),
                Designation = e.Designation.Trim(),
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                JobDescription = string.IsNullOrWhiteSpace(e.JobDescription) ? null : e.JobDescription.Trim()
            })
            .ToList();

        model.Experiences = validExperiences;

        model.FullName = model.FullName.Trim();
        model.Email = model.Email.Trim();
        model.DepartmentName = model.DepartmentName.Trim();
        model.Pincode = model.Pincode.Trim();
        model.City = model.City.Trim();
        model.State = model.State.Trim();
        model.Country = model.Country.Trim();
        model.CreatedAt = DateTime.UtcNow;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Employees.Add(model);
        await _context.SaveChangesAsync();

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> GetDepartments()
    {
        var departmentNames = await _context.Departments
            .Where(d => d.isActive)
            .OrderBy(d => d.Name)
            .Select(d => d.Name)
            .ToListAsync();

        return Ok(departmentNames);
    }
}