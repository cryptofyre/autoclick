using System;
using System.Collections.Generic;

namespace autoclick.Models;

public class Profile
{
    public string Name { get; set; } = "Untitled";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;

    public ClickAction? SimpleAction { get; set; }
    public int SimpleIntervalMs { get; set; } = 100;

    public ClickSequence? Sequence { get; set; }

    public List<ActionBlock>? Blocks { get; set; }
}
