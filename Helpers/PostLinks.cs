using aznews.Utilities;

namespace aznews.Helpers
{
    public static class PostLinks
    {
        public static string Build(string title, long id) =>
            "/" + Functions.TitleSlugGeneration("post", title, id);
    }
}