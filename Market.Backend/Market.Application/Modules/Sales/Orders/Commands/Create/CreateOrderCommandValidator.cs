using Market.Domain.Entities.Sales;

namespace Market.Application.Modules.Sales.Orders.Commands.Create;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.PaymentMethod)
            .NotNull().WithMessage("Način plaćanja je obavezan.")
            .When(x => x.GuestTableToken is not null);

        RuleFor(x => x.PaymentMethod)
            .IsInEnum().WithMessage("Način plaćanja nije ispravan.");

        RuleFor(x => x.Note)
            .MaximumLength(OrderEntity.Constraints.NoteMaxLength)
            .WithMessage("Napomena za narudžbu može imati najviše {MaxLength} znakova.");

        RuleForEach(x => x.Items).NotNull().WithMessage("Narudžba sadrži neispravnu stavku.");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Narudžba mora imati bar jednu stavku.");

        RuleFor(x => x.Items)
            .Must(items => items.Select(i => i.ProductId).Distinct().Count() == items.Count)
            .WithMessage("Isti proizvod se ne može pojaviti više puta u narudžbi.")
            .When(x => x.Items is not null && x.Items.All(i => i is not null));

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ExpectedUnitPrice)
                .NotNull().WithMessage("Cijena proizvoda je obavezna.");
        }).When(x => x.GuestTableToken is not null);

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId)
                .GreaterThan(0).WithMessage("Proizvod je obavezan.");

            item.RuleFor(i => i.ExpectedUnitPrice)
                .GreaterThanOrEqualTo(0).WithMessage("Cijena ne može biti negativna.");

            item.RuleFor(i => i.Note)
                .MaximumLength(OrderItemEntity.NoteMaxLength)
                .WithMessage("Napomena za stavku može imati najviše {MaxLength} znakova.");

            item.RuleFor(i => i.Quantity)
                .InclusiveBetween(1, OrderEntity.Constraints.MaxQuantity).WithMessage("Količina mora biti između 1 i 999.")
                .Must(q => q == decimal.Truncate(q)).WithMessage("Količina mora biti cijeli broj.");
        });
    }
}
