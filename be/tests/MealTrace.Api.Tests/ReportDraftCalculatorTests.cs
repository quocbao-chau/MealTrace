using System.Text.Json;
using MealTrace.Application.Features.Reports.Draft;

namespace MealTrace.Api.Tests;

public sealed class ReportDraftCalculatorTests
{
    private static Guid Id(int value) => Guid.Parse($"00000000-0000-0000-0000-{value:000000000000}");
    private static readonly DateOnly Day = new(2026, 11, 19);
    private static readonly DateTimeOffset Moment = new(2026, 11, 19, 12, 0, 0, TimeSpan.FromHours(7));

    private static DraftInputs Example()
    {
        var use = new DraftIngredientUse(Id(501), Id(500), Id(502), 1000, "g",
            [new(Id(601), Id(602), Id(603), "Farm A", "lot A", Day, 600, "g"),
             new(Id(611), Id(612), Id(613), "Farm B", "lot B", Day.AddDays(-1), 0.4m, "kg")], null);
        var serving = new DraftServing(Id(201), Id(101), Day, "Lunch", Id(1), 1, 12, Id(901), Moment,
            [new(Id(401), Id(402), [use])]);
        return new(new(Day, Day, [Id(1)], ["Lunch"]),
            [new(Id(301), Id(101), Day, "Lunch", Id(1), 1, 10, "worker", Moment),
             new(Id(302), Id(101), Day, "Lunch", Id(1), 2, 12, "admin", Moment)], [serving]);
    }

    private static DraftErrorCode Error(DraftInputs input) =>
        Assert.Throws<DraftCalculationException>(() => ReportDraftCalculator.Calculate(input)).Code;

    [Fact] public void LatestSettlementReplacesHistoricalCount()
    {
        var result = ReportDraftCalculator.Calculate(Example());
        Assert.Equal(12, result.SettledPortions);
        Assert.Equal(Id(302), result.Meals.Single().SettlementVersionId);
    }

    [Fact] public void MultipleClassesAndSessionsAreIndependent()
    {
        var data = Example();
        var second = data.Servings[0] with { VersionId = Id(202), ClassId = Id(2), ServedPortions = 5,
            Dishes = [new(Id(403), Id(404), [data.Servings[0].Dishes[0].IngredientUses[0] with
                { Id = Id(503), Allocations = [new(Id(621), Id(622), Id(623), "Farm C", null, Day, 1000, "g")] }])] };
        var third = second with { VersionId = Id(203), MealDayId = Id(102), Date = Day.AddDays(1),
            ClassId = Id(1), ServedPortions = 3,
            Dishes = [new(Id(405), Id(406), [second.Dishes[0].IngredientUses[0] with { Id = Id(504),
                Allocations = [new(Id(631), Id(632), Id(633), "Farm D", null, Day, 1000, "g")] }])] };
        var input = data with { Scope = new(Day, Day.AddDays(1), [Id(2), Id(1)], ["Lunch"]),
            Settlements = [..data.Settlements, new(Id(303), Id(101), Day, "Lunch", Id(2), 1, 5, "worker", Moment),
                new(Id(304), Id(102), Day.AddDays(1), "Lunch", Id(1), 1, 3, "worker", Moment)],
            Servings = [..data.Servings, second, third] };
        var result = ReportDraftCalculator.Calculate(input);
        Assert.Equal(20, result.SettledPortions);
        Assert.Equal(20, result.ServedPortions);
        Assert.Equal(3, result.Meals.Count);
    }

    [Fact] public void SettledAndServedPortionsRemainSeparate()
    {
        var data = Example();
        var result = ReportDraftCalculator.Calculate(data with { Servings = [data.Servings[0] with { ServedPortions = 9 }] });
        Assert.Equal(12, result.SettledPortions);
        Assert.Equal(9, result.ServedPortions);
    }

    [Fact] public void TwoPhysicalSourcesCoverOneUse()
    {
        var result = ReportDraftCalculator.Calculate(Example());
        var use = result.Meals.Single().Dishes.Single().IngredientUses.Single();
        Assert.Equal(1000, use.QuantityGrams);
        Assert.Equal(new decimal[] { 600, 400 }, use.Allocations.Select(a => a.QuantityGrams).ToArray());
        Assert.Null(use.SourceGap);
        Assert.False(result.HasSourceGap);
    }

    [Fact] public void MissingFourHundredGramsRequiresExplicitGap()
    {
        var data = Example();
        var use = data.Servings[0].Dishes[0].IngredientUses[0] with
        { Allocations = [data.Servings[0].Dishes[0].IngredientUses[0].Allocations[0]], SourceGap = new(400, "g", "Receipt not documented") };
        var result = ReportDraftCalculator.Calculate(WithUse(data, use));
        Assert.True(result.HasSourceGap);
        Assert.Equal(400, result.Meals[0].Dishes[0].IngredientUses[0].SourceGap!.QuantityGrams);
        Assert.Single(result.Meals[0].Dishes[0].IngredientUses[0].Allocations);
    }

    [Fact] public void MissingAllocationWithoutGapIsRejected()
    {
        var data = Example();
        var use = data.Servings[0].Dishes[0].IngredientUses[0] with
        { Allocations = [data.Servings[0].Dishes[0].IngredientUses[0].Allocations[0]] };
        Assert.Equal(DraftErrorCode.SourceBalance, Error(WithUse(data, use)));
    }

    [Theory]
    [InlineData("ml")]
    [InlineData("piece")]
    [InlineData("G")]
    public void UnsupportedUnitsAreRejected(string unit)
    {
        var data = Example();
        var use = data.Servings[0].Dishes[0].IngredientUses[0] with { Unit = unit };
        Assert.Equal(DraftErrorCode.UnsupportedUnit, Error(WithUse(data, use)));
    }

    [Fact] public void ExcessPrecisionIsRejected()
    {
        var data = Example();
        var use = data.Servings[0].Dishes[0].IngredientUses[0] with { Quantity = 1000.0001m };
        Assert.Equal(DraftErrorCode.InvalidQuantity, Error(WithUse(data, use)));
    }

    [Fact] public void DuplicateSettlementVersionNumberIsRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.DuplicateVersion, Error(data with
        { Settlements = [..data.Settlements, data.Settlements[1] with { VersionId = Id(303) }] }));
    }

    [Fact] public void ReusedSettlementIdentityAcrossClassesIsRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.DuplicateVersion, Error(data with
        { Scope = data.Scope with { ClassIds = [Id(1), Id(2)] }, Settlements = [..data.Settlements,
            data.Settlements[0] with { ClassId = Id(2) }] }));
    }

    [Fact] public void DuplicateServingVersionNumberIsRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.DuplicateVersion, Error(data with
        { Servings = [..data.Servings, data.Servings[0] with { VersionId = Id(204) }] }));
    }

    [Fact] public void MissingVersionIdentityIsRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.InvalidIdentity, Error(data with
        { Servings = [data.Servings[0] with { VersionId = Guid.Empty }] }));
    }

    [Fact] public void InvalidPeriodAndDuplicateSelectionAreRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.InvalidScope, Error(data with { Scope = data.Scope with { PeriodEnd = Day.AddDays(-1) } }));
        Assert.Equal(DraftErrorCode.InvalidScope, Error(data with { Scope = data.Scope with { ClassIds = [Id(1), Id(1)] } }));
    }

    [Fact] public void CrossScopeRowsAreRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.InvalidScope, Error(data with
        { Settlements = [data.Settlements[0] with { MealType = "Breakfast" }] }));
    }

    [Fact] public void ConflictingMealDayMetadataIsRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.ConflictingReference, Error(data with
        { Scope = data.Scope with { MealTypes = ["Lunch", "Breakfast"] },
            Servings = [data.Servings[0] with { MealType = "Breakfast" }] }));
    }

    [Fact] public void OutputIsDeterministicForReorderedInput()
    {
        var data = Example();
        var reversed = data with { Settlements = data.Settlements.Reverse().ToArray(),
            Scope = data.Scope with { ClassIds = data.Scope.ClassIds.Reverse().ToArray() } };
        Assert.Equal(JsonSerializer.Serialize(ReportDraftCalculator.Calculate(data)),
            JsonSerializer.Serialize(ReportDraftCalculator.Calculate(reversed)));
    }

    [Fact] public void ProvenanceAndFrozenSupplierDetailsArePreserved()
    {
        var line = ReportDraftCalculator.Calculate(Example()).Meals[0];
        var use = line.Dishes[0].IngredientUses[0];
        Assert.Equal(Id(201), line.ServingVersionId);
        Assert.Equal(Id(901), line.RecordedById);
        Assert.Equal(Moment, line.RecordedAt);
        Assert.Equal("admin", line.SettledBy);
        Assert.Equal(Moment, line.SettledAt);
        Assert.Equal(Id(402), line.Dishes[0].RecipeVersionId);
        Assert.Equal(Id(502), use.NutrientVersionId);
        Assert.Equal((Id(602), Id(603), "Farm A", "lot A", Day),
            (use.Allocations[0].SourceEntryVersionId, use.Allocations[0].SupplierRevisionId,
             use.Allocations[0].SupplierName, use.Allocations[0].SupplierReference, use.Allocations[0].ReferenceDate));
        Assert.Equal(DraftState.Draft, ReportDraftCalculator.Calculate(Example()).State);
    }

    [Fact] public void EmptyServingGraphIsRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.MissingServing, Error(data with { Servings = [] }));
        Assert.Equal(DraftErrorCode.MissingServing, Error(data with
        { Servings = [data.Servings[0] with { Dishes = [] }] }));
    }

    [Fact] public void MissingSettlementIsRejected()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.MissingSettlement, Error(data with { Settlements = [] }));
    }

    [Fact] public void MissingNutrientVersionIsFlaggedWithoutInventedNutrition()
    {
        var data = Example();
        var use = data.Servings[0].Dishes[0].IngredientUses[0] with { NutrientVersionId = null };
        var result = ReportDraftCalculator.Calculate(WithUse(data, use));
        Assert.True(result.HasNutritionGap);
        Assert.Null(result.Meals[0].Dishes[0].IngredientUses[0].NutrientVersionId);
    }

    [Fact] public void PlannedEstimateCannotReplaceActualUse()
    {
        var data = Example();
        Assert.Equal(DraftErrorCode.InvalidStructure, Error(data with { Servings = [data.Servings[0] with
        { Dishes = [data.Servings[0].Dishes[0] with { IngredientUses = [] }] }] }));
    }

    [Fact] public void SupplierNameCannotBeInferredFromNutrientReference()
    {
        var data = Example();
        var use = data.Servings[0].Dishes[0].IngredientUses[0];
        var source = use.Allocations[0] with { SupplierName = "" };
        Assert.Equal(DraftErrorCode.InvalidSource, Error(WithUse(data, use with
        { Allocations = [source, use.Allocations[1]] })));
    }

    [Fact] public void LatestServingVersionIsSelected()
    {
        var data = Example();
        var old = data.Servings[0] with { VersionId = Id(200), Version = 1, ServedPortions = 8,
            Dishes = [new(Id(410), Id(411), [data.Servings[0].Dishes[0].IngredientUses[0] with
                { Id = Id(510), Allocations = [new(Id(640), Id(641), Id(642), "Old Farm", null, Day, 1000, "g")] }])] };
        var latest = data.Servings[0] with { VersionId = Id(201), Version = 2 };
        var result = ReportDraftCalculator.Calculate(data with { Servings = [latest, old] });
        Assert.Equal(12, result.ServedPortions);
        Assert.Equal(Id(201), result.Meals[0].ServingVersionId);
    }

    [Fact] public void ConflictingFrozenDetailsForOneSourceVersionAreRejected()
    {
        var data = Example();
        var use = data.Servings[0].Dishes[0].IngredientUses[0];
        var second = use with { Id = Id(550), Allocations =
            [use.Allocations[0] with { Id = Id(650), SupplierName = "Another supplier" },
             use.Allocations[1] with { Id = Id(651) }] };
        var serving = data.Servings[0] with { Dishes =
            [data.Servings[0].Dishes[0] with { IngredientUses = [use, second] }] };
        Assert.Equal(DraftErrorCode.ConflictingReference, Error(data with { Servings = [serving] }));
    }

    private static DraftInputs WithUse(DraftInputs data, DraftIngredientUse use) => data with
    { Servings = [data.Servings[0] with { Dishes = [data.Servings[0].Dishes[0] with { IngredientUses = [use] }] }] };
}
