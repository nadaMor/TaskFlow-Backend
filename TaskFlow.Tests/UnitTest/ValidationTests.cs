using System.ComponentModel.DataAnnotations;
using TaskFlow.Core.DTOs.Auth;
using TaskFlow.Core.DTOs.Projects;
using TaskFlow.Core.DTOs.Tasks;
using TaskFlow.Core.DTOs.Users;

namespace TaskFlow.Tests.UnitTest;

public class ValidationTests
{
    [Fact]
    public void RegisterDtoAcceptsValidValues()
    {
        var dto = new RegisterDto
        {
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.test",
            Password = "strong-password"
        };

        Assert.Empty(Validate(dto));
    }

    [Fact]
    public void RegisterDtoRejectsInvalidRequiredValues()
    {
        var dto = new RegisterDto
        {
            FirstName = "A",
            LastName = string.Empty,
            Email = "invalid-email",
            Password = "short"
        };

        var invalidMembers = Validate(dto)
            .SelectMany(error => error.MemberNames)
            .ToHashSet();

        Assert.Contains(nameof(RegisterDto.FirstName), invalidMembers);
        Assert.Contains(nameof(RegisterDto.LastName), invalidMembers);
        Assert.Contains(nameof(RegisterDto.Email), invalidMembers);
        Assert.Contains(nameof(RegisterDto.Password), invalidMembers);
    }

    [Fact]
    public void CreateTaskDtoRejectsTitleAndDescriptionOutsideLengthLimits()
    {
        var dto = new CreateTaskDto
        {
            Title = "ab",
            Description = new string('d', 1001)
        };

        var invalidMembers = Validate(dto)
            .SelectMany(error => error.MemberNames)
            .ToHashSet();

        Assert.Contains(nameof(CreateTaskDto.Title), invalidMembers);
        Assert.Contains(nameof(CreateTaskDto.Description), invalidMembers);
    }

    [Fact]
    public void CreateProjectDtoRejectsShortNameAndLongDescription()
    {
        var dto = new CreateProjectDto
        {
            Name = "ab",
            Description = new string('d', 501),
            StartDate = DateTime.UtcNow
        };

        var invalidMembers = Validate(dto)
            .SelectMany(error => error.MemberNames)
            .ToHashSet();

        Assert.Contains(nameof(CreateProjectDto.Name), invalidMembers);
        Assert.Contains(nameof(CreateProjectDto.Description), invalidMembers);
    }

    [Fact]
    public void ChangePasswordDtoRequiresCurrentAndMinimumLengthNewPassword()
    {
        var dto = new ChangePasswordDto
        {
            CurrentPassword = string.Empty,
            NewPassword = "1234567"
        };

        var invalidMembers = Validate(dto)
            .SelectMany(error => error.MemberNames)
            .ToHashSet();

        Assert.Contains(nameof(ChangePasswordDto.CurrentPassword), invalidMembers);
        Assert.Contains(nameof(ChangePasswordDto.NewPassword), invalidMembers);
    }

    private static IReadOnlyCollection<ValidationResult> Validate(object value)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(
            value, new ValidationContext(value), results, validateAllProperties: true);

        return results;
    }
}