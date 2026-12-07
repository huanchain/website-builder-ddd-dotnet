namespace WebsiteBuilder.Application.Common;

public static class KafkaTopics
{
    public const string UserEvents = "siteforge.users.events";
    public const string WebsiteEvents = "siteforge.websites.events";
    public const string PageEvents = "siteforge.pages.events";

    public static readonly string[] All = [UserEvents, WebsiteEvents, PageEvents];
}
