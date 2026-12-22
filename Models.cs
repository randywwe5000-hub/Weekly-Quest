using System.Text.Json;

public class Quest {
  public string Id { get; set; } = Guid.NewGuid().ToString();
  public string Title { get; set; }
  public string Area { get; set; }
  public string Unit { get; set; }
  public double Target { get; set; }
  public DateTime Due { get; set; }
  public override string ToString() => Title;
}
public class Goal {
  public string Title { get; set; }
  public string QuestId { get; set; }
  public string Unit { get; set; }
  public double Target { get; set; }
  public DateTime Week { get; set; }
  public List<Entry> Log { get; set; } = new();
  public double Done() => Log.Sum(e => e.Amount);
}
public class Entry { public DateTime At { get; set; } public double Amount { get; set; } }
public class Data { public List<Quest> Quests { get; set; } = new(); public List<Goal> Goals { get; set; } = new(); }

