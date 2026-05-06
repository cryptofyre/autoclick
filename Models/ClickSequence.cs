using System.Collections.ObjectModel;

namespace autoclick.Models;

public class ClickSequence
{
    public string Name { get; set; } = "Untitled";
    public ObservableCollection<ClickAction> Actions { get; set; } = new();
    public int DelayBetweenActionsMs { get; set; } = 100;
    public int RepeatCount { get; set; }
}
