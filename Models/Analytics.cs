namespace journal_app.Models
{
    public class StreakInfo
    {
        public int CurrentStreak { get; set; }
        public int LongestStreak { get; set; }
        public List<DateTime> MissedDays { get; set; } = new();
        public DateTime? LastEntryDate { get; set; }
    }

    public class MoodDistribution
    {
        public int PositiveCount { get; set; }
        public int NeutralCount { get; set; }
        public int NegativeCount { get; set; }
        public int TotalEntries { get; set; }

        public double PositivePercentage => TotalEntries > 0 ? (double)PositiveCount / TotalEntries * 100 : 0;
        public double NeutralPercentage => TotalEntries > 0 ? (double)NeutralCount / TotalEntries * 100 : 0;
        public double NegativePercentage => TotalEntries > 0 ? (double)NegativeCount / TotalEntries * 100 : 0;
    }

    public class MoodFrequency
    {
        public MoodType Mood { get; set; }
        public int Count { get; set; }
        public double Percentage { get; set; }
    }

    public class TagFrequency
    {
        public string TagName { get; set; } = string.Empty;
        public int Count { get; set; }
        public double Percentage { get; set; }
    }

    public class WordCountTrend
    {
        public DateTime Date { get; set; }
        public int WordCount { get; set; }
    }

    public class AnalyticsData
    {
        public StreakInfo Streak { get; set; } = new();
        public MoodDistribution MoodDistribution { get; set; } = new();
        public List<MoodFrequency> MoodFrequencies { get; set; } = new();
        public MoodType? MostFrequentMood { get; set; }
        public List<TagFrequency> TagFrequencies { get; set; } = new();
        public double AverageWordCount { get; set; }
        public List<WordCountTrend> WordCountTrends { get; set; } = new();
        public int TotalEntries { get; set; }
        public DateTime? FirstEntryDate { get; set; }
        public DateTime? LastEntryDate { get; set; }
    }

    public class DateRangeFilter
    {
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
