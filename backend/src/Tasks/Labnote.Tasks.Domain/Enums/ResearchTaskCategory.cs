namespace Labnote.Tasks.Domain.Enums;

// Values start at 1 so an unset value (0) fails validation instead of passing as LiteratureReview.
public enum ResearchTaskCategory
{
    LiteratureReview = 1,
    DataCollection = 2,
    Experiment = 3,
    Analysis = 4,
    Documentation = 5,
    Other = 6
}
