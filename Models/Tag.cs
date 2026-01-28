namespace journal_app.Models
{
    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsPreDefined { get; set; }

        public static List<string> GetPreDefinedTags()
        {
            return new List<string>
            {
                "Work", "Career", "Studies", "Family", "Friends", "Relationships",
                "Health", "Fitness", "Personal Growth", "Self-care", "Hobbies",
                "Travel", "Nature", "Finance", "Spirituality", "Birthday", "Holiday",
                "Vacation", "Celebration", "Exercise", "Reading", "Writing", "Cooking",
                "Meditation", "Yoga", "Music", "Shopping", "Parenting", "Projects",
                "Planning", "Reflection"
            };
        }
    }
}
