namespace WebApplicationTest.DTo
{
    public class QuestionDTo
    {
        public string QuestionText { get; set; } = string.Empty;
        public string QuestionType { get; set; } = "single";
        public int WeightPoints { get; set; }
        public string? ImageUrl { get; set; }
        public List<CreateOptionDTo> Options { get; set; } = [];
    }
}
