using System;
using System.Collections.Generic;
using UnityEngine;

// The production queue lives with UserManager while the town scene is unloaded.
internal sealed class BuildingProduction
{
    private readonly StandRecipeData recipe;
    private readonly int capacity;
    private readonly bool autoContinue;
    private readonly Dictionary<string, int> requirements = new Dictionary<string, int>();
    private PBuildingCraft craft;

    public readonly Dictionary<string, int> Inputs = new Dictionary<string, int>();
    public string OutputItemId;
    public int OutputCount;
    public bool IsProcessing => craft != null;
    public event Action Completed;

    public BuildingProduction(PBuildingInfo data, int standId, StandRecipeData recipe,
        List<StandRecipeInputData> inputs, bool useSecondInput, int capacity, bool autoContinue)
    {
        this.recipe = recipe;
        this.capacity = capacity;
        this.autoContinue = autoContinue;

        foreach (var input in inputs)
        {
            if (input == null)
                continue;
            AddRequirement(input.inputItemId1, input.inputCount);
            if (useSecondInput)
                AddRequirement(input.inputItemId2, input.inputCount);
        }

        string key = PBuildingInfo.GetKey(standId);
        if (data.Materials.TryGetValue(key, out var materials) && materials != null)
        {
            foreach (var item in materials)
                if (!item.IsEmpty)
                    Inputs[item.itemId] = item.count;
        }

        if (data.Products.TryGetValue(key, out var products) && products != null && products.Count > 0)
        {
            OutputItemId = products[0].itemId;
            OutputCount = products[0].count;
        }

        if (data.Crafts.TryGetValue(key, out var savedCraft) && savedCraft != null)
            craft = new PBuildingCraft
            {
                ItemId = savedCraft.ItemId,
                Count = savedCraft.Count,
                RemainingSeconds = savedCraft.RemainingSeconds
            };
    }

    private void AddRequirement(int itemId, int count)
    {
        if (itemId <= 0 || count <= 0)
            return;

        string key = itemId.ToString();
        requirements.TryGetValue(key, out int previous);
        requirements[key] = previous + count;
    }

    public bool TryStart()
    {
        string outputId = recipe.outputItemId.ToString();
        if (IsProcessing || requirements.Count == 0 || recipe.outputItemId <= 0 ||
            recipe.outputCount <= 0 || recipe.outputCount > capacity - OutputCount ||
            (OutputCount > 0 && OutputItemId != outputId))
            return false;

        foreach (var item in requirements)
            if (!Inputs.TryGetValue(item.Key, out int count) || count < item.Value)
                return false;

        foreach (var item in requirements)
            Inputs[item.Key] -= item.Value;

        craft = new PBuildingCraft
        {
            ItemId = outputId,
            Count = recipe.outputCount,
            RemainingSeconds = Mathf.Max(0f, recipe.ProcessTime)
        };
        return true;
    }

    public bool Advance(float elapsed)
    {
        bool completed = false;
        while (craft != null && elapsed >= craft.RemainingSeconds)
        {
            elapsed -= craft.RemainingSeconds;
            OutputItemId = craft.ItemId;
            OutputCount += craft.Count;
            int producedCount = craft.Count;
            craft = null;
            UserManager.Ins.RecordProducedIngredient(recipe.outputItemId, producedCount);
            completed = true;
            Completed?.Invoke();
            if (autoContinue)
                TryStart();
        }

        if (craft != null)
            craft.RemainingSeconds -= elapsed;
        return completed;
    }

    public void Capture(PBuildingInfo data, int standId)
    {
        string key = PBuildingInfo.GetKey(standId);
        var materials = new List<ItemStack>();
        foreach (var item in Inputs)
            if (item.Value > 0)
                materials.Add(new ItemStack { itemId = item.Key, count = item.Value });
        data.Materials[key] = materials;
        data.SetProduct(standId, OutputItemId, OutputCount);

        if (craft == null)
            data.Crafts.Remove(key);
        else
            data.Crafts[key] = craft;
    }
}
