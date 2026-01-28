namespace journal_app.Models
{
    public class Mood
    {
        public MoodType Type { get; set; }
        public MoodCategory Category { get; set; }

        public static MoodCategory GetMoodCategory(MoodType moodType)
        {
            return moodType switch
            {
                MoodType.Happy or MoodType.Excited or MoodType.Relaxed or MoodType.Grateful or MoodType.Confident => MoodCategory.Positive,
                MoodType.Calm or MoodType.Thoughtful or MoodType.Curious or MoodType.Nostalgic or MoodType.Bored => MoodCategory.Neutral,
                MoodType.Sad or MoodType.Angry or MoodType.Stressed or MoodType.Lonely or MoodType.Anxious => MoodCategory.Negative,
                _ => MoodCategory.Neutral
            };
        }

        public static string GetMoodEmoji(MoodType moodType)
        {
            return moodType switch
            {
                // Positive
                MoodType.Happy => "Happy",
                MoodType.Excited => "Excited",
                MoodType.Relaxed => "Relaxed",
                MoodType.Grateful => "Grateful",
                MoodType.Confident => "Confident",
                    
                // Neutral
                MoodType.Calm => "Calm",
                MoodType.Thoughtful => "Thoughtful",
                MoodType.Curious => "Curious",
                MoodType.Nostalgic => "Nostalgic",
                MoodType.Bored => "Bored",
                    
                // Negative
                MoodType.Sad => "Sad",
                MoodType.Angry => "Angry",
                MoodType.Stressed => "Stressed",
                MoodType.Lonely => "Lonely",
                MoodType.Anxious => "Anxious",
                    
                _ => "Unknown"
            };
        }
    }
}
