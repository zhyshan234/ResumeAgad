namespace ResumeAgad.Core;

/// <summary>A made-up person, for trying the app and for tests.</summary>
public static class SampleData
{
    /// <summary>The made-up person, together with the sections that only the user has. The usual sections have the same IDs in both.</summary>
    public static SavedData CreateFor(SavedData data)
    {
        var sample = Create();
        return sample with
        {
            Sections = [.. sample.Sections, .. data.Sections.Where(section => sample.Sections.TrueForAll(other => other.Id != section.Id))],
        };
    }

    public static SavedData Create() => new()
    {
        Profile = new Profile
        {
            Name = "Alex Sample",
            Headline = "Digital Marketing Specialist",
            Location = "Quezon City, Philippines",
            Phone = "(02) 5550 0142",
            Email = "alex.sample@example.com",
            Links =
            [
                new ProfileLink { Id = "l1", Label = "Portfolio", Url = "alexsample.example.com" },
                new ProfileLink { Id = "l2", Label = "Blog", Url = "notes.alexsample.example.com" },
            ],
        },
        Sections =
        [
            new Section
            {
                Id = "summary", Kind = SectionKind.Text, Title = "Summary",
                Text = "Digital marketer with four years of experience running email and paid social campaigns for retail brands. Known for clear reporting and for testing ideas on a small budget before scaling them.",
            },
            new Section
            {
                Id = "education", Kind = SectionKind.Education, Title = "Education",
                Entries =
                [
                    new Entry
                    {
                        Id = "e1",
                        Title = "Bachelor of Science in Business Administration, Marketing",
                        Organization = "Example University",
                        Dates = "2018 – 2022",
                        Location = "Manila",
                        Points =
                        [
                            new Point { Id = "e1a", Text = "Led the student marketing club, which ran three campus campaigns a year." },
                        ],
                    },
                ],
            },
            new Section
            {
                Id = "experience", Kind = SectionKind.Experience, Title = "Experience",
                Entries =
                [
                    new Entry
                    {
                        Id = "j1",
                        Title = "Digital Marketing Associate",
                        Organization = "Example Retail Co.",
                        Dates = "Mar 2024 – Present",
                        Location = "Makati",
                        Points =
                        [
                            new Point { Id = "j1a", Text = "Raised email click rate from 2.1% to 3.4% in six months by testing subject lines and send times." },
                            new Point { Id = "j1b", Text = "Managed a monthly ad budget of ₱150,000 across Facebook and Instagram." },
                            new Point { Id = "j1c", Text = "Built a weekly dashboard that replaced three separate manual reports." },
                            new Point { Id = "j1d", Text = "Wrote product stories for the company blog, published twice a month." },
                        ],
                    },
                    new Entry
                    {
                        Id = "j2",
                        Title = "Marketing Assistant",
                        Organization = "Example Foods Inc.",
                        Dates = "Jun 2022 – Feb 2024",
                        Location = "Pasig",
                        Points =
                        [
                            new Point { Id = "j2a", Text = "Wrote and scheduled 20 social media posts a month for two product lines." },
                            new Point { Id = "j2b", Text = "Coordinated four in-store launches with the sales and design teams." },
                            new Point { Id = "j2c", Text = "Edited packaging copy and recipe cards for eight new products." },
                        ],
                    },
                    new Entry
                    {
                        Id = "j3",
                        Title = "Content Intern",
                        Organization = "Example Media Group",
                        Dates = "Jan 2022 – May 2022",
                        Location = "Manila",
                        Points =
                        [
                            new Point { Id = "j3a", Text = "Researched and drafted 15 lifestyle articles, 12 of which were published." },
                        ],
                    },
                ],
            },
            new Section
            {
                Id = "projects", Kind = SectionKind.Projects, Title = "Projects",
                Entries =
                [
                    new Entry
                    {
                        Id = "p1",
                        Title = "Local Shop Online Launch",
                        Tools = "Shopify, Meta Ads Manager",
                        Link = "alexsample.example.com/shop",
                        Points =
                        [
                            new Point { Id = "p1a", Text = "Set up an online store and a first ad campaign for a family bakery, which brought in 120 orders in its first month." },
                        ],
                    },
                    new Entry
                    {
                        Id = "p2",
                        Title = "Neighborhood Food Guide",
                        Tools = "WordPress, Canva",
                        Link = "alexsample.example.com/food",
                        Points =
                        [
                            new Point { Id = "p2a", Text = "Wrote and designed a 24-page guide to small food businesses in Quezon City." },
                        ],
                    },
                ],
            },
            new Section
            {
                Id = "skills", Kind = SectionKind.Skills, Title = "Skills",
                Entries =
                [
                    new Entry
                    {
                        Id = "s1",
                        Title = "Marketing",
                        Text = "Email campaigns, paid social, search engine optimization, A/B testing",
                    },
                    new Entry
                    {
                        Id = "s2",
                        Title = "Writing",
                        Text = "Blog articles, product copy, editing, content calendars",
                    },
                    new Entry
                    {
                        Id = "s3",
                        Title = "Tools",
                        Text = "Google Analytics, Meta Ads Manager, Mailchimp, Excel, Canva",
                    },
                    new Entry
                    {
                        Id = "s4",
                        Title = "Languages",
                        Text = "English, Filipino",
                    },
                ],
            },
            new Section
            {
                Id = "certs", Kind = SectionKind.Certificates, Title = "Achievements & Certifications",
                Entries =
                [
                    new Entry
                    {
                        Id = "c1",
                        Title = "Example Analytics Certificate",
                        Dates = "2024",
                    },
                ],
            },
        ],
        Resumes =
        [
            new Resume
            {
                Id = "r1",
                Name = "Digital marketing specialist",
                ChangedAt = new DateTimeOffset(2026, 12, 21, 9, 30, 0, TimeSpan.FromHours(8)),
                JobPosting = "Digital Marketing Specialist (made-up example)\n\nWhat you will do\n- Plan and run email campaigns for our online store\n- Manage paid ads on Facebook and Instagram\n- Report results to the team every week\n\nWhat we are looking for\n- 3 or more years in digital marketing\n- Experience with A/B testing and Google Analytics\n- Clear written English",
                HiddenIds = ["l2", "j1d", "j2c", "j3", "p2", "s2", "e1a"],
                SectionOrder = ["summary", "experience", "projects", "skills", "education", "certs"],
            },
            new Resume
            {
                Id = "r2",
                Name = "Content writer",
                ChangedAt = new DateTimeOffset(2026, 12, 18, 14, 15, 0, TimeSpan.FromHours(8)),
                Headline = "Content Writer",
                HiddenIds = ["j1b", "j1c", "j2b", "p1", "s1", "c1", "certs", "l1", "e1a"],
                SectionOrder = ["summary", "experience", "projects", "skills", "education", "certs"],
                ItemOrder = new Dictionary<string, ImmutableList<string>>
                {
                    ["j1"] = ["j1d", "j1a", "j1b", "j1c"],
                    ["j2"] = ["j2c", "j2a", "j2b"],
                    ["projects"] = ["p2", "p1"],
                    ["skills"] = ["s2", "s3", "s4", "s1"],
                }.ToImmutableDictionary(),
                Wording = new Dictionary<string, string>
                {
                    ["summary"] = "Writer with four years of experience in retail and food marketing. Turns product details into clear stories for blogs, packaging and social media.",
                }.ToImmutableDictionary(),
            },
        ],

        LastUsedResumeId = "r1",
    };
}
