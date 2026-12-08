using FitnessClub.Application.Membership.Plans;
using FluentValidation;

namespace FitnessClub.Application.Membership;

// Перевірка вхідних даних реєстрації учасника
public sealed class RegisterMemberCommandValidator : AbstractValidator<RegisterMemberCommand>
{
    public RegisterMemberCommandValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop; // для поля показується лише перша помилка

        RuleFor(c => c.FullName)
            .NotEmpty().WithMessage("Вкажіть ім'я учасника.")
            .Length(2, 100).WithMessage("Ім'я має містити від 2 до 100 символів.");

        RuleFor(c => c.Email)
            .NotEmpty().WithMessage("Вкажіть електронну пошту.")
            .MaximumLength(100).WithMessage("Пошта має містити не більше 100 символів.")
            .EmailAddress().WithMessage("Некоректний формат електронної пошти.");
    }
}

// Перевірка оформлення абонемента: тип із каталогу і дата початку не в минулому
public sealed class BuySubscriptionCommandValidator : AbstractValidator<BuySubscriptionCommand>
{
    public BuySubscriptionCommandValidator(IMembershipPlanCatalog plans, TimeProvider clock)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(c => c.Plan)
            .NotEmpty().WithMessage("Вкажіть тип абонемента.")
            .Must(code => plans.Codes.Contains(code!.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Невідомий тип абонемента. Допустимі: {string.Join(", ", plans.Codes)}.");

        RuleFor(c => c.StartDate)
            .Must(date => date >= clock.Today()).When(c => c.StartDate is not null)
            .WithMessage("Абонемент не можна оформити заднім числом.");
    }
}
