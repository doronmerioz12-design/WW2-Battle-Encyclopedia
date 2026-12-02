using System.Text.Json.Serialization;

namespace ww2_book_project.models;

/// <summary>
/// Represents the root JSON response returned by the MediaWiki Action API search endpoint (<c>list=search</c>).
/// </summary>
/// <param name="Query">The nested query payload containing search results, or <see langword="null"/> if absent.</param>
public record WikiSearchResponseDto(
    [property: JsonPropertyName("query")] WikiSearchQueryDto? Query
);

/// <summary>
/// Represents the <c>query</c> object inside a MediaWiki search API response.
/// </summary>
/// <param name="Search">The ordered list of matching search result items.</param>
public record WikiSearchQueryDto(
    [property: JsonPropertyName("search")] List<WikiSearchItemDto> Search
);

/// <summary>
/// Represents an individual article entry returned by the MediaWiki search API.
/// </summary>
/// <param name="Title">The Wikipedia article title.</param>
/// <param name="Snippet">An HTML-highlighted excerpt showing where the search terms matched.</param>
public record WikiSearchItemDto(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("snippet")] string Snippet
);

/// <summary>
/// Represents the root JSON response returned by the MediaWiki Action API page content endpoint (<c>prop=revisions</c>).
/// </summary>
/// <param name="Query">The nested query container holding the matched pages dictionary.</param>
public record WikiPageContentDto(
    [property: JsonPropertyName("query")] WikiPagesContainerDto? Query
);

/// <summary>
/// Represents the <c>query</c> container holding a dictionary of Wikipedia pages keyed by page ID.
/// </summary>
/// <param name="Pages">A dictionary mapping MediaWiki page IDs (or <c>"-1"</c> for missing pages) to page details.</param>
public record WikiPagesContainerDto(
    [property: JsonPropertyName("pages")] Dictionary<string, WikiPageDetailDto> Pages
);

/// <summary>
/// Represents metadata and revision history for a single Wikipedia page.
/// </summary>
/// <param name="Title">The canonical title of the Wikipedia article (after any normalization or redirects).</param>
/// <param name="Revisions">The list of requested page revisions, or <see langword="null"/> if the page does not exist.</param>
public record WikiPageDetailDto(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("revisions")] List<WikiRevisionDto>? Revisions
);

/// <summary>
/// Represents a single MediaWiki revision entry containing content slots.
/// </summary>
/// <param name="Slots">The container for revision content slots (such as the <c>main</c> slot).</param>
public record WikiRevisionDto(
    [property: JsonPropertyName("slots")] WikiSlotsDto? Slots
);

/// <summary>
/// Represents the <c>slots</c> object inside a MediaWiki revision.
/// </summary>
/// <param name="Main">The primary content slot containing the article's raw Wikitext.</param>
public record WikiSlotsDto(
    [property: JsonPropertyName("main")] WikiMainSlotDto? Main
);

/// <summary>
/// Represents the <c>main</c> revision slot holding the raw Wikitext body.
/// </summary>
/// <param name="Content">The raw Wikitext source mapped from the JSON <c>"*"</c> property.</param>
public record WikiMainSlotDto(
    [property: JsonPropertyName("*")] string Content
);

/// <summary>
/// Represents the JSON response returned by the Wikipedia REST API summary endpoint (<c>/api/rest_v1/page/summary/{title}</c>).
/// </summary>
/// <param name="Title">The display title of the summarized Wikipedia article.</param>
/// <param name="Extract">The plain-text introductory summary paragraph of the article.</param>
public record WikiSummaryDto(
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("extract")] string Extract
);