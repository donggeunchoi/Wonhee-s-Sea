internal enum MainQuestGoal
{
    CatchFish,
    ProduceSushi,
    ProduceAnySushi
}

internal sealed class MainQuestData
{
    public static readonly MainQuestData[] StageOne =
    {
        new MainQuestData(MainQuestGoal.CatchFish, 10000, 1, 0, "숭어 잡기"),
        new MainQuestData(MainQuestGoal.CatchFish, 10001, 3, 0, "새우 잡기"),
        new MainQuestData(MainQuestGoal.CatchFish, 10006, 5, 0, "광어 잡기"),
        new MainQuestData(MainQuestGoal.CatchFish, 10000, 7, 0, "숭어 잡기"),
        new MainQuestData(MainQuestGoal.CatchFish, 10001, 10, 0, "새우 잡기"),
        new MainQuestData(MainQuestGoal.ProduceSushi, 30000, 1, 0, "숭어초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceSushi, 30001, 3, 0, "새우초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceSushi, 30007, 5, 0, "광어초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceSushi, 30000, 7, 0, "숭어초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceSushi, 30001, 10, 0, "새우초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceAnySushi, 0, 10, 1, "전체 초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceAnySushi, 0, 20, 1, "전체 초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceAnySushi, 0, 30, 1, "전체 초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceAnySushi, 0, 40, 1, "전체 초밥 만들기"),
        new MainQuestData(MainQuestGoal.ProduceAnySushi, 0, 50, 1, "전체 초밥 만들기")
    };

    public const int GoldReward = 100;
    public readonly MainQuestGoal Goal;
    public readonly int ItemId;
    public readonly int Target;
    public readonly int Cumulative;
    public readonly string Label;

    private MainQuestData(MainQuestGoal goal, int itemId, int target, int cumulative, string label)
    {
        Goal = goal;
        ItemId = itemId;
        Target = target;
        Cumulative = cumulative;
        Label = label;
    }
}
