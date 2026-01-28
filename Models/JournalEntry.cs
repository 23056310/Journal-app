namespace journal_app.Models
{
    public class JournalEntry
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public bool IsMarkdown { get; set; } = true;
        
        // Mood tracking
        public MoodType PrimaryMood { get; set; }
        public List<MoodType> SecondaryMoods { get; set; } = new();
        
        // Organization
        public int? CategoryId { get; set; }
        public Category? Category { get; set; }
        public List<Tag> Tags { get; set; } = new();
        
        // Metadata
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int WordCount { get; set; }

        public void CalculateWordCount()
        {
            if (string.IsNullOrWhiteSpace(Content))
            {
                WordCount = 0;
                return;
            }

            var words = Content.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            WordCount = words.Length;
        }
    }
}
