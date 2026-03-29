using FluentValidation;
using TaskManager.API.Models.DTOs;

namespace TaskManager.API.Validators;

// Base validator with rules shared between create and update
public abstract class TaskRequestValidatorBase<T> : AbstractValidator<T>
    where T : TaskRequestBase
{
    protected TaskRequestValidatorBase()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.DueDate).NotEmpty();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.UserId).GreaterThan(0);
    }
}

public class CreateTaskRequestValidator : TaskRequestValidatorBase<CreateTaskRequest>
{
    public CreateTaskRequestValidator()
    {
        RuleFor(x => x.DueDate)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("Due date must be in the future.");
    }
}

public class UpdateTaskRequestValidator : TaskRequestValidatorBase<UpdateTaskRequest> { }
