namespace NetLMS.Domain.Loans;

public enum GradeLevel
{
    Primary,
    Secondary,
}

public static class GradeLevelExtensions
{
    extension(GradeLevel level)
    {
        public int LastGrade => level == GradeLevel.Primary ? 6 : 5;
    }
}
