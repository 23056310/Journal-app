using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using journal_app.Models;
using Color = QuestPDF.Helpers.Colors;

namespace journal_app.Services
{
    public class PdfExportService
    {
        public byte[] ExportJournalEntries(List<JournalEntry> entries, bool includeAnalytics = true, AnalyticsData? analytics = null)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header()
                        .Text("Journal Entries Export")
                        .SemiBold().FontSize(20).FontColor(Color.Blue.Medium);

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(x =>
                        {
                            x.Spacing(20);

                            foreach (var entry in entries)
                            {
                                x.Item().Element(container => CreateEntrySection(container, entry));
                            }

                            if (includeAnalytics && analytics != null)
                            {
                                x.Item().Element(container => CreateAnalyticsSection(container, analytics));
                            }
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Page ");
                            x.CurrentPageNumber();
                            x.Span(" of ");
                            x.TotalPages();
                        });
                });
            });

            using var stream = new MemoryStream();
            document.GeneratePdf(stream);
            return stream.ToArray();
        }

        private static void CreateEntrySection(QuestPDF.Infrastructure.IContainer container, JournalEntry entry)
        {
            container.Border(1).BorderColor(Color.Grey.Lighten2).Background(Color.Grey.Lighten4)
                .Padding(10)
                .Column(x =>
                {
                    x.Spacing(5);

                    // Entry header with date and title
                    x.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text($"Date: {entry.Date:MMMM dd, yyyy}").SemiBold();
                            col.Item().Text(entry.Title).FontSize(14).SemiBold();
                        });

                        // Mood indicators
                        row.ConstantItem(150).Column(col =>
                        {
                            col.Item().AlignRight().Text($"Mood: {entry.PrimaryMood}");
                            
                            if (entry.SecondaryMoods.Any())
                            {
                                col.Item().AlignRight().Text($"Secondary: {string.Join(", ", entry.SecondaryMoods)}");
                            }
                        });
                    });

                    // Content
                    x.Item().Text(entry.Content);

                    // Metadata
                    if (entry.Tags.Any() || entry.Category != null)
                    {
                        x.Item().Element(container => CreateMetadataSection(container, entry));
                    }
                });
        }

        private static void CreateMetadataSection(QuestPDF.Infrastructure.IContainer container, JournalEntry entry)
        {
            container.Row(row =>
            {
                if (entry.Tags.Any())
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Tags:");
                        col.Item().Text(string.Join(", ", entry.Tags.Select(t => t.Name))).FontSize(10);
                    });
                }

                if (entry.Category != null)
                {
                    row.ConstantItem(100).Column(col =>
                    {
                        col.Item().Text("Category:");
                        col.Item().Text(entry.Category.Name).FontSize(10);
                    });
                }
            });
        }

        private static void CreateAnalyticsSection(QuestPDF.Infrastructure.IContainer container, AnalyticsData analytics)
        {
            container.Border(1).BorderColor(Color.Blue.Medium).Background(Color.Blue.Lighten3)
                .Padding(10)
                .Column(x =>
                {
                    x.Spacing(10);

                    x.Item().Text("Analytics Summary").SemiBold().FontSize(16);

                    // Streak information
                    x.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("Streaks").SemiBold();
                            col.Item().Text($"Current Streak: {analytics.Streak.CurrentStreak}");
                            col.Item().Text($"Longest Streak: {analytics.Streak.LongestStreak}");
                            col.Item().Text($"Total Entries: {analytics.TotalEntries}");
                        });

                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("Mood Distribution").SemiBold();
                            col.Item().Text($"Positive: {analytics.MoodDistribution.PositivePercentage:F1}% ({analytics.MoodDistribution.PositiveCount})");
                            col.Item().Text($"Neutral: {analytics.MoodDistribution.NeutralPercentage:F1}% ({analytics.MoodDistribution.NeutralCount})");
                            col.Item().Text($"Negative: {analytics.MoodDistribution.NegativePercentage:F1}% ({analytics.MoodDistribution.NegativeCount})");
                        });
                    });

                    // Top moods
                    if (analytics.MoodFrequencies.Any())
                    {
                        x.Item().Text("Top 5 Moods").SemiBold();
                        foreach (var moodFreq in analytics.MoodFrequencies.Take(5))
                        {
                            x.Item().Text($"{moodFreq.Mood}: {moodFreq.Count} entries ({moodFreq.Percentage:F1}%)");
                        }
                    }

                    // Top tags
                    if (analytics.TagFrequencies.Any())
                    {
                        x.Item().Text("Top 5 Tags").SemiBold();
                        foreach (var tagFreq in analytics.TagFrequencies.Take(5))
                        {
                            x.Item().Text($"{tagFreq.TagName}: {tagFreq.Count} entries ({tagFreq.Percentage:F1}%)");
                        }
                    }

                    // Word count info
                    x.Item().Text($"Average Word Count: {analytics.AverageWordCount:F0}");
                });
        }
    }
}