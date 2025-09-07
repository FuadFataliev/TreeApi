namespace TreeApi.DTO;

public class MJournal
{
    public long Id { get; set; }
    public long EventId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Text { get; set; } = null!;
}

public class MJournalInfo
{
    public long Id { get; set; }
    public long EventId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class VJournalFilter
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? Search { get; set; }
}

public class MNode
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public List<MNode> Children { get; set; } = [];
}

public class MNodeName
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
}

public class MNewNode
{
    public string TreeName { get; set; } = null!;
    public long ParentNodeId { get; set; }
    public string Name { get; set; } = null!;
}

public class MRange_MJournalInfo
{
    public int Skip { get; set; }
    public int Count { get; set; }
    public List<MJournalInfo> Items { get; set; } = new();
}

public class TokenInfo
{
    public string Token { get; set; } = null!;
}
