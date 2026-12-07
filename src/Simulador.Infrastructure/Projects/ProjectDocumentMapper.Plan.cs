using Simulador.Application;

namespace Simulador.Infrastructure.Projects;

internal sealed record PlanDocument(PlanImageDocument? Background, PlanWall[]? Walls, PlanLabel[]? Labels, SavedPlanView[]? Views);

internal sealed record PlanImageDocument(byte[] Bytes, int PixelWidth, int PixelHeight, double MetresPerPixel);

internal static partial class ProjectDocumentMapper
{
    private const int PlanVersion = 17;

    private static PlanDocument? WritePlan(PlantPlan? plan)
    {
        if (plan is not { HasContent: true }) return null;
        var image = plan.Background;
        return new(image is null ? null : new(image.Bytes.ToArray(), image.PixelWidth, image.PixelHeight, image.MetresPerPixel),
            plan.Walls.IsEmpty ? null : plan.Walls.ToArray(),
            plan.Labels.IsEmpty ? null : plan.Labels.ToArray(),
            plan.Views.IsEmpty ? null : plan.Views.ToArray());
    }

    private static PlantPlan? ReadPlan(PlanDocument? document)
    {
        if (document is null) return null;
        try
        {
            var image = document.Background;
            var plan = new PlantPlan(image is null ? null : new(image.Bytes, image.PixelWidth, image.PixelHeight, image.MetresPerPixel),
                document.Walls, document.Labels, document.Views);
            return plan.HasContent ? plan : null;
        }
        catch (ArgumentException error)
        {
            throw new ProjectFormatException(error.Message, ProjectFormatError.InvalidProject, "$.plan", error);
        }
    }
}
