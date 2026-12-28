namespace Wattson.App;

internal sealed record Notice(string Id, string Title, string? Detail, string Glyph, bool Pending = false, bool Urgent = false);
